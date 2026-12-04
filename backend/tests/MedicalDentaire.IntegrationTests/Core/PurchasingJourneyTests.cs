using System.Text.Json.Nodes;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;
using static MedicalDentaire.IntegrationTests.Core.Api;

namespace MedicalDentaire.IntegrationTests.Core;

/// <summary>
/// Purchase to pay through the HTTP API: order → partial receipt with a rejected unit → backorder receipt (lots, expiry,
/// serials) → supplier invoice with a price variance → discount credit note → payment. Every step checks stock, CUMP,
/// supplier balance and statement, document numbers and the activity journal.
/// </summary>
[Collection(CoreCollection.Name)]
public sealed class PurchasingJourneyTests(ApiFactory factory)
{
    [Fact]
    public async Task Purchase_order_to_supplier_payment_keeps_stock_cost_and_balance_exact()
    {
        var api = new Api(await factory.LoginAsync());
        var (main, _) = await api.WarehouseAsync("CAS");
        var (gloves, glovesSku) = await api.NewProductAsync("JP-GNT");
        var (scanner, scannerSku) = await api.NewProductAsync("JP-SCN", serials: true);
        var supplier = await api.NewSupplierAsync("Fournisseur parcours");
        var rate = await api.DefaultTaxRateAsync();
        (await api.BalanceAsync("suppliers", supplier)).Should().Be(0);

        // 1. Purchase order: 10 gloves @ 100, 2 scanners @ 500.
        var order = await api.Post("/api/purchasing/orders", new
        {
            supplierId = supplier, warehouseId = main, documentDate = Today,
            lines = new object[]
            {
                new { variantId = gloves, quantity = 10m, unitPriceHt = 100m, discountPercent = 0m },
                new { variantId = scanner, quantity = 2m, unitPriceHt = 500m, discountPercent = 0m },
            },
        });
        var orderId = G(order, "id");
        var orderSeq = Seq(S(order, "number"), "BC");
        D(order, "totalHt").Should().Be(2000m);
        await api.Post($"/api/purchasing/orders/{orderId}/status", new { status = "Confirmed" });
        await api.AssertStatusLoggedAsync("purchase-orders", orderId, "Draft", "Confirmed");
        (await api.LevelAsync(glovesSku)).OnHand.Should().Be(0, "an order does not move stock");

        // 2. First receipt: 7 gloves of lot L1, one damaged (rejected), and both scanners with their serials.
        var r1 = await api.Post("/api/purchasing/receipts", new { purchaseOrderId = orderId });
        var r1Id = G(r1, "id");
        var r1Seq = Seq(S(r1, "number"), "BR");
        var l1 = "L1-" + glovesSku;
        await api.Post($"/api/purchasing/receipts/{r1Id}/scan", new { variantId = gloves, quantity = 7m, lotNumber = l1, expiryDate = "2030-06-30" });
        var s1 = "SN-" + Guid.NewGuid().ToString("N")[..8];
        var s2 = "SN-" + Guid.NewGuid().ToString("N")[..8];
        await api.Post($"/api/purchasing/receipts/{r1Id}/scan", new { variantId = scanner, quantity = 1m, serial = s1 });
        var scanned = await api.Post($"/api/purchasing/receipts/{r1Id}/scan", new { variantId = scanner, quantity = 1m, serial = s2 });
        var glovesLine = Items(scanned).Single(l => G(l, "variantId") == gloves);
        await api.Put($"/api/purchasing/receipts/{r1Id}/lines/{G(glovesLine, "id")}", new
        {
            receivedQuantity = 7m, rejectedQuantity = 1m, lotNumber = l1, expiryDate = "2030-06-30", locationId = G(glovesLine, "locationId"),
            discrepancyType = "Damaged", discrepancyReason = "Carton écrasé", unitCost = 100m,
        });
        var validated = await api.Post($"/api/purchasing/receipts/{r1Id}/validate");
        Items(validated["receipt"]!).Single(l => G(l, "variantId") == gloves)["acceptedQuantity"]!.GetValue<decimal>().Should().Be(6);

        var level = await api.LevelAsync(glovesSku);
        level.Should().Be(new Level(6, 0, 6, 100m), "6 accepted units at the order price");
        (await api.LevelAsync(scannerSku)).Should().Be(new Level(2, 0, 2, 500m));
        (await api.LotOnHandAsync(gloves, l1)).Should().Be(6);
        (await api.Get($"/api/stock/serials?variantId={scanner}")).AsArray().Select(s => s!.GetValue<string>()).Should().BeEquivalentTo([s1, s2]);
        var poAfterR1 = await api.Get($"/api/purchasing/orders/{orderId}");
        S(poAfterR1, "status").Should().Be("PartiallyReceived");
        Items(poAfterR1).Single(l => G(l, "variantId") == gloves)["processed"]!.GetValue<decimal>().Should().Be(6, "the rejected unit stays due (backorder)");
        await api.AssertStatusLoggedAsync("receipts", r1Id, "Draft", "Validated");
        // Stock journal: one entry movement per lot line and per serial, by the user who validated.
        var r1Moves = await api.MovementsAsync(S(r1, "number"));
        r1Moves.Should().HaveCount(3).And.OnlyContain(m => S(m, "userName") == "Administrateur Démo" && S(m, "type") == "Receipt");
        r1Moves.Sum(m => D(m, "quantity")).Should().Be(8);
        (await api.BalanceAsync("suppliers", supplier)).Should().Be(0, "a receipt is not a debt until invoiced");

        // 3. Backorder: the second receipt expects the 4 gloves still due; they come with lot L2.
        var r2 = await api.Post("/api/purchasing/receipts", new { purchaseOrderId = orderId });
        var r2Id = G(r2, "id");
        Seq(S(r2, "number"), "BR").Should().Be(r1Seq + 1);
        Items(r2).Single(l => G(l, "variantId") == gloves)["expectedQuantity"]!.GetValue<decimal>().Should().Be(4);
        var l2 = "L2-" + glovesSku;
        await api.Post($"/api/purchasing/receipts/{r2Id}/scan", new { variantId = gloves, quantity = 4m, lotNumber = l2, expiryDate = "2029-01-31" });
        await api.Post($"/api/purchasing/receipts/{r2Id}/validate");
        (await api.LevelAsync(glovesSku)).Should().Be(new Level(10, 0, 10, 100m));
        S(await api.Get($"/api/purchasing/orders/{orderId}"), "status").Should().Be("Received");

        // 4. Two gloves of L1 leave (breakage) before the supplier invoice arrives.
        var exit = await api.AdjustAsync(main, G(glovesLine, "locationId"), gloves, -2, l1, null);
        Seq(S(exit, "number"), "AJ");
        (await api.LevelAsync(glovesSku)).Should().Be(new Level(8, 0, 8, 100m));

        // 5. Supplier invoice of both receipts: L1 is invoiced at 110 instead of 100.
        var draft = await api.Post("/api/purchasing/invoices/from-receipts", new { receiptIds = new[] { r1Id, r2Id } });
        var invoiceId = G(draft, "id");
        var lines = Items(draft).Select(l => new
        {
            id = (Guid?)G(l, "id"), variantId = G(l, "variantId"), quantity = D(l, "quantity"),
            unitPriceHt = S(l, "description").EndsWith($"(lot {l1})", StringComparison.Ordinal) ? 110m : D(l, "unitPriceHt"),
            discountPercent = 0m, description = S(l, "description"),
        }).ToArray();
        lines.Should().HaveCount(3);
        await api.Put($"/api/purchasing/invoices/{invoiceId}", new { supplierId = supplier, supplierReference = "FAC-" + glovesSku, documentDate = Today, lines });
        var invoice = await api.Post($"/api/purchasing/invoices/{invoiceId}/validate");
        Seq(S(invoice, "number"), "FF");
        D(invoice, "totalHt").Should().Be(6 * 110m + 4 * 100m + 2 * 500m);
        var invoiceTtc = D(invoice, "totalTtc");
        invoiceTtc.Should().Be(D(invoice, "totalHt") + Items(invoice).Sum(l => D(l, "totalTax")));
        Items(invoice).Should().OnlyContain(l => D(l, "taxRate") == rate);
        await api.AssertStatusLoggedAsync("supplier-invoices", invoiceId, "Draft", "Validated");

        // CUMP: 4 of the 6 L1 units are still on the shelf → (8 × 100 + 4 × 10) / 8 = 105; the 2 gone are a price variance of 20.
        (await api.LevelAsync(glovesSku)).AverageCost.Should().Be(105m);
        var variance = (await api.Get($"/api/purchasing/price-variances?supplierInvoiceId={invoiceId}"))["items"]!.AsArray().Single()!;
        D(variance, "stockQuantity").Should().Be(4);
        D(variance, "amount").Should().Be(20m);
        (await api.BalanceAsync("suppliers", supplier)).Should().Be(invoiceTtc);

        // 6. Discount credit note on the invoice: 5 per unit on lot L2 (all 4 still in stock) → CUMP (8 × 105 − 20) / 8 = 102.5.
        var credit = await api.Post("/api/purchasing/credit-notes/from-invoice", new { supplierInvoiceId = invoiceId });
        var creditId = G(credit, "id");
        var creditLines = Items(credit).Select(l => new
        {
            id = (Guid?)G(l, "id"), variantId = G(l, "variantId"), quantity = D(l, "quantity"),
            unitPriceHt = S(l, "description").Contains($"(lot {l2})", StringComparison.Ordinal) ? 5m : 0m, discountPercent = 0m,
            description = S(l, "description"), goodsReceiptLineId = l["goodsReceiptLineId"]?.GetValue<Guid?>(),
        }).Where(l => l.unitPriceHt > 0).ToArray();
        creditLines.Should().ContainSingle();
        await api.Put($"/api/purchasing/credit-notes/{creditId}", new
        {
            supplierId = supplier, type = "Discount", documentDate = Today, reason = "Remise de fin d'année", supplierInvoiceId = invoiceId, lines = creditLines,
        });
        var creditValidated = await api.Post($"/api/purchasing/credit-notes/{creditId}/validate");
        Seq(S(creditValidated, "number"), "AVF");
        var creditTtc = D(creditValidated, "totalTtc");
        creditTtc.Should().Be(20m + Math.Round(20m * rate / 100m, 2));
        (await api.LevelAsync(glovesSku)).AverageCost.Should().Be(102.5m);
        await api.AssertStatusLoggedAsync("supplier-credit-notes", creditId, "Draft", "Validated");
        var afterCredit = await api.Get($"/api/purchasing/invoices/{invoiceId}");
        D(afterCredit, "balance").Should().Be(invoiceTtc - creditTtc);
        (await api.BalanceAsync("suppliers", supplier)).Should().Be(invoiceTtc - creditTtc);

        // 7. Payment of the rest by transfer: the invoice is paid, the supplier owes nothing.
        var payment = await api.Post("/api/payments/out", new
        {
            supplierId = supplier, method = "Transfer", amount = invoiceTtc - creditTtc, paymentDate = Today, reference = "VIR-" + glovesSku,
        });
        Seq(S(payment, "number"), "DEC");
        D(payment, "unallocated").Should().Be(0);
        S(await api.Get($"/api/purchasing/invoices/{invoiceId}"), "status").Should().Be("Paid");
        (await api.BalanceAsync("suppliers", supplier)).Should().Be(0);
        var statement = await api.StatementAsync("suppliers", supplier);
        Items(statement, "entries").Select(e => S(e, "kind")).Should().Contain(["SupplierInvoice", "Payment"]);
        D(statement, "closingBalance").Should().Be(0);

        // Stock unchanged by the money side; the order is still listed with its number.
        (await api.LevelAsync(glovesSku)).Should().Be(new Level(8, 0, 8, 102.5m));
        Seq(S(await api.Get($"/api/purchasing/orders/{orderId}"), "number"), "BC").Should().Be(orderSeq);
    }

    [Fact]
    public async Task Receipt_with_a_missing_line_closes_the_backorder_only_when_declared()
    {
        var api = new Api(await factory.LoginAsync());
        var (main, _) = await api.WarehouseAsync("CAS");
        var (variant, sku) = await api.NewProductAsync("JP-MIS");
        var supplier = await api.NewSupplierAsync("Fournisseur manquant");
        var order = await api.Post("/api/purchasing/orders", new
        {
            supplierId = supplier, warehouseId = main, documentDate = Today,
            lines = new[] { new { variantId = variant, quantity = 5m, unitPriceHt = 40m, discountPercent = 0m } },
        });
        var orderId = G(order, "id");
        await api.Post($"/api/purchasing/orders/{orderId}/status", new { status = "Confirmed" });

        var receipt = await api.Post("/api/purchasing/receipts", new { purchaseOrderId = orderId });
        var rid = G(receipt, "id");
        var line = Items(await api.Post($"/api/purchasing/receipts/{rid}/scan", new { variantId = variant, quantity = 3m, lotNumber = "M-" + sku, expiryDate = "2030-01-31" })).Single();
        D(line, "expectedQuantity").Should().Be(5);
        await api.Post($"/api/purchasing/receipts/{rid}/validate");
        S(await api.Get($"/api/purchasing/orders/{orderId}"), "status").Should().Be("PartiallyReceived");
        (await api.LevelAsync(sku)).Should().Be(new Level(3, 0, 3, 40m));

        // The supplier will not deliver the 2 left: the order is closed, nothing more is expected.
        await api.Post($"/api/purchasing/orders/{orderId}/status", new { status = "Closed" });
        S(await api.Get($"/api/purchasing/orders/{orderId}"), "status").Should().Be("Closed");
        (await api.RawPost("/api/purchasing/receipts", new { purchaseOrderId = orderId })).StatusCode.IsClientError().Should().BeTrue("a closed order cannot be received");
        await api.AssertStatusLoggedAsync("purchase-orders", orderId, "PartiallyReceived", "Closed");
    }
}
