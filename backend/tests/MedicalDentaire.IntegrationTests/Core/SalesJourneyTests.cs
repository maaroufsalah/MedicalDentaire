using System.Text.Json.Nodes;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;
using static MedicalDentaire.IntegrationTests.Core.Api;

namespace MedicalDentaire.IntegrationTests.Core;

/// <summary>
/// Order to cash through the HTTP API: quote → order (reservation) → partial delivery (FEFO) → invoice → payment with
/// allocation → credit notes (applied, then customer credit) → refund → order closed. Each step checks physical,
/// reserved and available stock, the customer balance and statement, numbers and the activity journal.
/// </summary>
[Collection(CoreCollection.Name)]
public sealed class SalesJourneyTests(ApiFactory factory)
{
    [Fact]
    public async Task Quote_to_refund_keeps_stock_reservations_and_customer_balance_exact()
    {
        var api = new Api(await factory.LoginAsync());
        var (main, shelf) = await api.WarehouseAsync("CAS");
        var (variant, sku) = await api.NewProductAsync("JS-DES");
        var customer = await api.NewCustomerAsync("Clinique Atlas parcours");
        var rate = await api.DefaultTaxRateAsync();
        decimal Ttc(decimal ht) => ht + Math.Round(ht * rate / 100m, 2, MidpointRounding.AwayFromZero);

        // Stock: 20 of lot A (expires late), 10 of lot B (expires first).
        var lotA = "A-" + sku;
        var lotB = "B-" + sku;
        await api.AdjustAsync(main, shelf, variant, 20, lotA, new DateOnly(2029, 1, 31));
        await api.AdjustAsync(main, shelf, variant, 10, lotB, new DateOnly(2028, 6, 30));
        (await api.LevelAsync(sku)).Should().BeEquivalentTo(new { OnHand = 30m, Reserved = 0m, Available = 30m });

        // 1. Quote of 12 @ 50 HT, accepted and converted: the order reserves 12 when confirmed.
        var quote = await api.Post("/api/sales/quotes", new
        {
            customerId = customer, documentDate = Today, validUntil = Today.AddDays(30),
            lines = new[] { new { variantId = variant, quantity = 12m, unitPriceHt = 50m, discountPercent = 0m } },
        });
        var quoteId = G(quote, "id");
        Seq(S(quote, "number"), "DV");
        D(quote, "totalTtc").Should().Be(Ttc(600m));
        await api.Post($"/api/sales/quotes/{quoteId}/status", new { status = "Sent" });
        var order = await api.Post($"/api/sales/quotes/{quoteId}/convert", new { warehouseId = main });
        var orderId = G(order, "id");
        Seq(S(order, "number"), "CMD");
        (await api.LevelAsync(sku)).Reserved.Should().Be(0, "a draft order reserves nothing");
        await api.Post($"/api/sales/orders/{orderId}/confirm");
        (await api.LevelAsync(sku)).Should().BeEquivalentTo(new { OnHand = 30m, Reserved = 12m, Available = 18m });
        await api.AssertStatusLoggedAsync("sales-orders", orderId, "Draft", "Confirmed");
        (await api.BalanceAsync("customers", customer)).Should().Be(0, "an order is not a debt");

        // 2. Partial delivery: the proposal follows FEFO (lot B first); the picker ships 8 of lot B only.
        var delivery = await api.Post($"/api/sales/orders/{orderId}/deliveries");
        var deliveryId = G(delivery, "id");
        var proposed = Items(delivery);
        proposed.Select(l => (S(l, "lotNumber"), D(l, "quantity"))).Should().Equal((lotB, 10m), (lotA, 2m));
        var first = proposed[0];
        await api.Put($"/api/sales/deliveries/{deliveryId}", new
        {
            deliveryDate = Today,
            lines = new[] { new { id = G(first, "id"), salesOrderLineId = G(first, "salesOrderLineId"), quantity = 8m, locationId = G(first, "locationId"), lotId = G(first, "lotId"), serials = Array.Empty<string>() } },
        });
        var shipped = await api.Post($"/api/sales/deliveries/{deliveryId}/validate");
        Seq(S(shipped, "number"), "BL");
        (await api.LevelAsync(sku)).Should().BeEquivalentTo(new { OnHand = 22m, Reserved = 4m, Available = 18m });
        (await api.LotOnHandAsync(variant, lotB)).Should().Be(2);
        S(await api.Get($"/api/sales/orders/{orderId}"), "status").Should().Be("PartiallyDelivered");
        var shippedMoves = await api.MovementsAsync(S(shipped, "number"));
        shippedMoves.Should().OnlyContain(m => S(m, "type") == "Delivery" && m["to"] == null && S(m, "lotNumber") == lotB);
        shippedMoves.Sum(m => D(m, "quantity")).Should().Be(8);
        await api.AssertStatusLoggedAsync("delivery-notes", deliveryId, "Draft", "Validated");

        // 3. Invoice of the delivery: provisional number, then the legal number at issue.
        var draft = await api.Post("/api/sales/invoices/from-deliveries", new { deliveryIds = new[] { deliveryId } });
        S(draft, "number").Should().StartWith("PROV-");
        var invoiceId = G(draft, "id");
        var invoice = await api.Post($"/api/sales/invoices/{invoiceId}/issue");
        var invoiceSeq = Seq(S(invoice, "number"), "FA");
        var invoiced = Ttc(400m);
        D(invoice, "totalTtc").Should().Be(invoiced);
        D(invoice, "balance").Should().Be(invoiced);
        await api.AssertStatusLoggedAsync("invoices", invoiceId, "Draft", "Issued");
        (await api.BalanceAsync("customers", customer)).Should().Be(invoiced);
        (await api.LevelAsync(sku)).OnHand.Should().Be(22, "invoicing a delivery does not move stock again");

        // 4. Payment of 300 by transfer, allocated to the invoice.
        var payment = await api.Post("/api/payments/in", new
        {
            customerId = customer, method = "Transfer", amount = 300m, paymentDate = Today, reference = "VIR-" + sku, autoAllocate = false,
            allocations = new[] { new { invoiceId, amount = 300m } },
        });
        Seq(S(payment, "number"), "ENC");
        D(payment, "unallocated").Should().Be(0);
        var afterPayment = await api.Get($"/api/sales/invoices/{invoiceId}");
        S(afterPayment, "status").Should().Be("PartiallyPaid");
        D(afterPayment, "balance").Should().Be(invoiced - 300m);
        (await api.BalanceAsync("customers", customer)).Should().Be(invoiced - 300m);

        // 5. Credit note of 2 units, back in stock (their lot B): it reduces what is owed on the invoice.
        var lineId = G(Items(invoice).Single(), "id");
        var credit = await api.Post("/api/sales/credit-notes", new { invoiceId, reason = "Flacons abîmés", restock = true, lines = new[] { new { invoiceLineId = lineId, quantity = 2m } } });
        var creditId = G(credit, "id");
        var credit1 = await api.Post($"/api/sales/credit-notes/{creditId}/issue");
        var creditSeq = Seq(S(credit1, "number"), "AV");
        D(credit1, "totalTtc").Should().Be(Ttc(100m));
        (await api.LevelAsync(sku)).Should().BeEquivalentTo(new { OnHand = 24m, Reserved = 4m, Available = 20m });
        (await api.LotOnHandAsync(variant, lotB)).Should().Be(4);
        D(await api.Get($"/api/sales/invoices/{invoiceId}"), "balance").Should().Be(invoiced - 300m - Ttc(100m));
        (await api.BalanceAsync("customers", customer)).Should().Be(invoiced - 300m - Ttc(100m));
        await api.AssertStatusLoggedAsync("credit-notes", creditId, "Draft", "Issued");

        // 6. The customer pays the rest: the invoice is paid.
        var rest = invoiced - 300m - Ttc(100m);
        await api.Post("/api/payments/in", new { customerId = customer, method = "Cheque", amount = rest, paymentDate = Today, reference = "CHQ-" + sku, chequeDueDate = Today });
        S(await api.Get($"/api/sales/invoices/{invoiceId}"), "status").Should().Be("Paid");
        (await api.BalanceAsync("customers", customer)).Should().Be(0);

        // 7. A later return of 1 unit (no restock): nothing is owed any more, so it becomes customer credit, then refunded.
        var late = await api.Post("/api/sales/credit-notes", new { invoiceId, reason = "Geste commercial", restock = false, lines = new[] { new { invoiceLineId = lineId, quantity = 1m } } });
        var lateId = G(late, "id");
        var credit2 = await api.Post($"/api/sales/credit-notes/{lateId}/issue");
        Seq(S(credit2, "number"), "AV").Should().Be(creditSeq + 1);
        D(credit2, "balance").Should().Be(Ttc(50m), "the whole credit is available");
        (await api.BalanceAsync("customers", customer)).Should().Be(-Ttc(50m));
        (await api.LevelAsync(sku)).OnHand.Should().Be(24, "no restock");

        var refund = await api.Post("/api/payments/refunds", new { customerId = customer, creditNoteId = lateId, amount = Ttc(50m), method = "Transfer", paymentDate = Today, reference = "RMB-" + sku });
        Seq(S(refund, "number"), "DEC");
        D(await api.Get($"/api/sales/credit-notes/{lateId}"), "balance").Should().Be(0);
        (await api.BalanceAsync("customers", customer)).Should().Be(0);

        // 8. Closing the order releases the 4 units never delivered.
        await api.Post($"/api/sales/orders/{orderId}/close");
        (await api.LevelAsync(sku)).Should().BeEquivalentTo(new { OnHand = 24m, Reserved = 0m, Available = 24m });

        // Statement: every movement, closing on zero (and on the list balance).
        var statement = await api.StatementAsync("customers", customer);
        Items(statement, "entries").Select(e => (S(e, "kind"), D(e, "debit"), D(e, "credit"))).Should().Equal(
            ("Invoice", invoiced, 0m), ("Payment", 0m, 300m), ("CreditNote", 0m, Ttc(100m)), ("Payment", 0m, rest), ("CreditNote", 0m, Ttc(50m)), ("Refund", Ttc(50m), 0m));
        D(statement, "closingBalance").Should().Be(0);

        // The invoice number is the next of the sequence for the next invoice issued.
        var next = await api.Post("/api/sales/invoices", new { customerId = customer, documentDate = Today, lines = new[] { new { variantId = variant, quantity = 1m, unitPriceHt = 1m, discountPercent = 0m } } });
        var nextSeq = Seq(S(await api.Post($"/api/sales/invoices/{G(next, "id")}/issue"), "number"), "FA");
        nextSeq.Should().BeGreaterThan(invoiceSeq);
    }

    [Fact]
    public async Task Credit_notes_of_one_invoice_line_never_credit_more_than_invoiced()
    {
        // CORE-02: 3 × 0.025 HT → line 0.08 HT; each return of 1 alone rounds to 0.03 HT, so three separate returns
        // would credit more than invoiced. The last return must credit exactly what remains on the line.
        var api = new Api(await factory.LoginAsync());
        var (variant, _) = await api.NewProductAsync("JS-CNT");
        var customer = await api.NewCustomerAsync("Cabinet centimes");
        var draft = await api.Post("/api/sales/invoices", new { customerId = customer, documentDate = Today, lines = new[] { new { variantId = variant, quantity = 3m, unitPriceHt = 0.025m, discountPercent = 0m } } });
        var line = Items(draft).Single();
        D(line, "totalHt").Should().Be(0.08m);
        var invoice = await api.Post($"/api/sales/invoices/{G(draft, "id")}/issue");
        var invoiced = D(invoice, "totalTtc");
        var credited = 0m;
        for (var i = 0; i < 3; i++)
        {
            var note = await api.Post("/api/sales/credit-notes", new { invoiceId = G(invoice, "id"), reason = "Retour " + i, restock = false, lines = new[] { new { invoiceLineId = G(line, "id"), quantity = 1m } } });
            credited += D(await api.Post($"/api/sales/credit-notes/{G(note, "id")}/issue"), "totalTtc");
        }

        credited.Should().Be(invoiced, "the last return credits exactly what remains on the line");
        (await api.BalanceAsync("customers", customer)).Should().Be(0);
    }
}
