using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class SalesTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed record Line(Guid Id, Guid VariantId, decimal Quantity, decimal UnitPriceHt, decimal Processed);
    internal sealed record Doc(Guid Id, string Number, string Status, decimal TotalTtc, decimal Balance, decimal CreditedAmount, List<Line> Lines);
    internal sealed record DeliveryLine(Guid Id, Guid SalesOrderLineId, decimal Quantity, string? LotNumber, DateOnly? ExpiryDate);
    internal sealed record Delivery(Guid Id, string Number, string Status, List<DeliveryLine> Lines);
    internal sealed record Customer(Guid Id, string Name, string? Type);
    internal sealed record Page<T>(List<T> Items);
    internal sealed record Stock(decimal OnHand, decimal Reserved);
    internal sealed record Price(decimal UnitPriceHt);
    internal sealed record Dated(Guid Id, string Status, DateOnly DocumentDate, DateOnly? DueDate, DateOnly? ValidUntil);
    internal sealed record EditableDeliveryLine(Guid Id, Guid SalesOrderLineId, decimal Quantity, Guid LocationId, Guid? LotId, List<string> Serials);
    internal sealed record EditableDelivery(Guid Id, string Status, List<EditableDeliveryLine> Lines);

    private static async Task<Stock> StockOf(HttpClient c, string sku) => (await c.GetFromJsonAsync<Page<Stock>>($"/api/stock/levels?q={sku}", Ct))!.Items.Single();

    /// <summary>Asserts a success status and shows the error body (code and message) when it is not.</summary>
    private static async Task<HttpResponseMessage> Ok(HttpResponseMessage response)
    {
        response.IsSuccessStatusCode.Should().BeTrue($"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri?.PathAndQuery} returned {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync(Ct)}");
        return response;
    }

    [Fact]
    public async Task Quote_to_credit_note_moves_stock_reservations_and_balances()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(client);
        var customer = (await client.GetFromJsonAsync<Page<Customer>>("/api/partners/customers?type=Clinic", Ct))!.Items[0];
        var variant = await StockTests.VariantAsync(client, "HAR-DES-1L");
        var price = await client.GetFromJsonAsync<Price>($"/api/sales/price?customerId={customer.Id}&variantId={variant.VariantId}&quantity=3", Ct);
        price!.UnitPriceHt.Should().Be(122.32m); // clinic → reseller list (−12 % of 139)
        var before = await StockOf(client, "HAR-DES-1L");

        var quote = await (await client.PostAsJsonAsync("/api/sales/quotes", new
        {
            customerId = customer.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { variantId = variant.VariantId, quantity = 3m, unitPriceHt = price.UnitPriceHt, discountPercent = 0m } },
        }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        var order = await (await client.PostAsJsonAsync($"/api/sales/quotes/{quote!.Id}/convert", new { warehouseId = main.Id }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        (await client.PostAsync($"/api/sales/orders/{order!.Id}/confirm", null, Ct)).EnsureSuccessStatusCode();
        (await StockOf(client, "HAR-DES-1L")).Reserved.Should().Be(before.Reserved + 3);

        var delivery = await (await client.PostAsync($"/api/sales/orders/{order.Id}/deliveries", null, Ct)).Content.ReadFromJsonAsync<Delivery>(Ct);
        delivery!.Lines.Sum(l => l.Quantity).Should().Be(3);
        delivery.Lines.Should().OnlyContain(l => l.LotNumber != null);
        (await client.PostAsync($"/api/sales/deliveries/{delivery.Id}/validate", null, Ct)).EnsureSuccessStatusCode();

        var afterDelivery = await StockOf(client, "HAR-DES-1L");
        afterDelivery.OnHand.Should().Be(before.OnHand - 3);
        afterDelivery.Reserved.Should().Be(before.Reserved);
        (await client.GetFromJsonAsync<Doc>($"/api/sales/orders/{order.Id}", Ct))!.Status.Should().Be("Delivered");

        var invoice = await (await client.PostAsJsonAsync("/api/sales/invoices/from-deliveries", new { deliveryIds = new[] { delivery.Id } }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        invoice!.Number.Should().StartWith("PROV-");
        var issued = await (await client.PostAsync($"/api/sales/invoices/{invoice.Id}/issue", null, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        issued!.Number.Should().MatchRegex(@"^FA-\d{4}-\d{5}$");
        issued.TotalTtc.Should().Be(440.35m); // 3 × 122.32 = 366.96 HT + 20 % VAT 73.39
        (await client.PutAsJsonAsync($"/api/sales/invoices/{issued.Id}", new { customerId = customer.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow), lines = Array.Empty<object>() }, Ct))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest); // issued invoices are immutable

        var credit = await (await client.PostAsJsonAsync("/api/sales/credit-notes", new
        {
            invoiceId = issued.Id, reason = "Flacon abîmé", restock = true, lines = new[] { new { invoiceLineId = issued.Lines[0].Id, quantity = 1m } },
        }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        (await client.PostAsync($"/api/sales/credit-notes/{credit!.Id}/issue", null, Ct)).EnsureSuccessStatusCode();

        var credited = await client.GetFromJsonAsync<Doc>($"/api/sales/invoices/{issued.Id}", Ct);
        credited!.CreditedAmount.Should().Be(146.78m);
        credited.Balance.Should().Be(440.35m - 146.78m);
        (await StockOf(client, "HAR-DES-1L")).OnHand.Should().Be(before.OnHand - 2);

        foreach (var (type, id, lang) in new[]
        {
            ("quote", quote.Id, "fr"), ("sales-order", order.Id, "ar"), ("delivery-note", delivery.Id, "ar-fr"),
            ("invoice", issued.Id, "fr"), ("invoice", issued.Id, "ar"), ("invoice", issued.Id, "ar-fr"), ("credit-note", credit.Id, "ar"),
        })
        {
            var pdf = await client.GetAsync($"/api/documents/{type}/{id}/pdf?lang={lang}", Ct);
            pdf.StatusCode.Should().Be(HttpStatusCode.OK, $"{type} in {lang}");
            pdf.Content.Headers.ContentType!.MediaType.Should().Be("application/pdf");
            var bytes = await pdf.Content.ReadAsByteArrayAsync(Ct);
            System.Text.Encoding.ASCII.GetString(bytes, 0, 4).Should().Be("%PDF");
        }

        (await client.GetAsync($"/api/documents/invoice/{issued.Id}/pdf?lang=de", Ct)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await client.GetAsync($"/api/documents/invoice/{Guid.NewGuid()}/pdf", Ct)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    internal sealed record PickedLine(decimal Quantity, decimal PickedQuantity, string? LotNumber);
    internal sealed record Picked(List<PickedLine> Lines);

    [Fact]
    public async Task Delivery_proposal_follows_the_earliest_expiry_and_a_scanned_lot_splits_one_unit()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(client);
        var shelf = main.Locations.Single(l => l.Code == "A-01");
        var customer = (await (await Ok(await client.PostAsJsonAsync("/api/partners/customers", new
        {
            name = "Clinique FEFO " + Guid.NewGuid().ToString("N")[..6], type = "Clinic", isActive = true, creditLimit = 0m,
            contacts = Array.Empty<object>(), addresses = Array.Empty<object>(),
        }, Ct))).Content.ReadFromJsonAsync<Customer>(Ct))!;
        var suffix = Guid.NewGuid().ToString("N")[..4].ToUpperInvariant();
        var variant = await PurchasingTests.NewProductAsync(client, "TST-FEFO-" + suffix);
        // Received latest expiry first, so the receipt order (FIFO) alone would give the wrong answer.
        foreach (var (lot, qty, expiry) in new[] { ("GNT-2712", 40m, new DateOnly(2027, 12, 31)), ("GNT-2709", 30m, new DateOnly(2027, 9, 30)), ("GNT-2702", 9m, new DateOnly(2027, 2, 28)), ("GNT-2806", 5m, new DateOnly(2028, 6, 30)) })
        {
            (await StockTests.AdjustAsync(client, main.Id, shelf.Id, variant, qty, lot + "-" + suffix, expiry)).Status.Should().Be("Validated");
        }

        var order = await (await Ok(await client.PostAsJsonAsync("/api/sales/orders", new
        {
            customerId = customer.Id, warehouseId = main.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { variantId = variant, quantity = 50m, unitPriceHt = 10m, discountPercent = 0m } },
        }, Ct))).Content.ReadFromJsonAsync<Doc>(Ct);
        await Ok(await client.PostAsync($"/api/sales/orders/{order!.Id}/confirm", null, Ct));

        // Reserved 9 + 30 + 11 at confirmation; the proposal must not start with the lot holding the biggest reservation.
        var delivery = await (await Ok(await client.PostAsync($"/api/sales/orders/{order.Id}/deliveries", null, Ct))).Content.ReadFromJsonAsync<Delivery>(Ct);
        delivery!.Lines.Select(l => (l.LotNumber, l.Quantity)).Should().Equal(("GNT-2702-" + suffix, 9m), ("GNT-2709-" + suffix, 30m), ("GNT-2712-" + suffix, 11m));

        // The picker takes one unit of a lot that was not proposed: one unit moves, the other lines keep their lot.
        var picked = await (await Ok(await client.PostAsJsonAsync($"/api/sales/deliveries/{delivery.Id}/pick", new { variantId = variant, lotNumber = "GNT-2806-" + suffix }, Ct))).Content.ReadFromJsonAsync<Picked>(Ct);
        picked!.Lines.Select(l => (l.LotNumber, l.Quantity, l.PickedQuantity)).Should().Equal(
            ("GNT-2702-" + suffix, 9m, 0m), ("GNT-2709-" + suffix, 30m, 0m), ("GNT-2712-" + suffix, 10m, 0m), ("GNT-2806-" + suffix, 1m, 1m));
        picked = await (await Ok(await client.PostAsJsonAsync($"/api/sales/deliveries/{delivery.Id}/pick", new { variantId = variant, lotNumber = "GNT-2702-" + suffix }, Ct))).Content.ReadFromJsonAsync<Picked>(Ct);
        picked!.Lines[0].PickedQuantity.Should().Be(1m);

        await Ok(await client.PostAsync($"/api/sales/deliveries/{delivery.Id}/validate", null, Ct));
        var level = await StockOf(client, "TST-FEFO-" + suffix);
        level.OnHand.Should().Be(34m);
        level.Reserved.Should().Be(0m);
    }

    [Fact]
    public async Task Cancelling_a_confirmed_order_releases_its_reservation()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(client);
        var customer = (await client.GetFromJsonAsync<Page<Customer>>("/api/partners/customers", Ct))!.Items[0];
        var variant = await StockTests.VariantAsync(client, "HUF-MIR5-12");
        var before = await StockOf(client, "HUF-MIR5-12");
        var order = await (await client.PostAsJsonAsync("/api/sales/orders", new
        {
            customerId = customer.Id, warehouseId = main.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { variantId = variant.VariantId, quantity = 5m, unitPriceHt = 220m, discountPercent = 0m } },
        }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        (await client.PostAsync($"/api/sales/orders/{order!.Id}/confirm", null, Ct)).EnsureSuccessStatusCode();
        (await StockOf(client, "HUF-MIR5-12")).Reserved.Should().Be(before.Reserved + 5);
        var draft = await (await client.PostAsync($"/api/sales/orders/{order.Id}/deliveries", null, Ct)).Content.ReadFromJsonAsync<Delivery>(Ct);
        (await client.PostAsync($"/api/sales/orders/{order.Id}/cancel", null, Ct)).EnsureSuccessStatusCode();
        (await StockOf(client, "HUF-MIR5-12")).Reserved.Should().Be(before.Reserved);
        (await client.GetFromJsonAsync<Delivery>($"/api/sales/deliveries/{draft!.Id}", Ct))!.Status.Should().Be("Cancelled");
    }

    [Fact]
    public async Task Closing_a_partly_delivered_order_releases_the_rest_and_cancels_its_draft_deliveries()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(client);
        var customer = (await client.GetFromJsonAsync<Page<Customer>>("/api/partners/customers", Ct))!.Items[0];
        var variant = await StockTests.VariantAsync(client, "HUF-MIR5-12");
        var before = await StockOf(client, "HUF-MIR5-12");
        var order = await (await client.PostAsJsonAsync("/api/sales/orders", new
        {
            customerId = customer.Id, warehouseId = main.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { variantId = variant.VariantId, quantity = 4m, unitPriceHt = 220m, discountPercent = 0m } },
        }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        (await client.PostAsync($"/api/sales/orders/{order!.Id}/close", null, Ct)).StatusCode.Should().Be(HttpStatusCode.BadRequest); // draft: nothing to settle
        (await client.PostAsync($"/api/sales/orders/{order.Id}/confirm", null, Ct)).EnsureSuccessStatusCode();

        // Deliver one unit only.
        var first = await (await client.PostAsync($"/api/sales/orders/{order.Id}/deliveries", null, Ct)).Content.ReadFromJsonAsync<EditableDelivery>(Ct);
        var keep = first!.Lines[0];
        (await client.PutAsJsonAsync($"/api/sales/deliveries/{first.Id}", new
        {
            deliveryDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { id = keep.Id, salesOrderLineId = keep.SalesOrderLineId, quantity = 1m, locationId = keep.LocationId, lotId = keep.LotId, serials = keep.Serials } },
        }, Ct)).EnsureSuccessStatusCode();
        (await client.PostAsync($"/api/sales/deliveries/{first.Id}/validate", null, Ct)).EnsureSuccessStatusCode();
        (await client.GetFromJsonAsync<Doc>($"/api/sales/orders/{order.Id}", Ct))!.Status.Should().Be("PartiallyDelivered");
        (await StockOf(client, "HUF-MIR5-12")).Reserved.Should().Be(before.Reserved + 3);
        (await client.PostAsync($"/api/sales/orders/{order.Id}/cancel", null, Ct)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var rest = await (await client.PostAsync($"/api/sales/orders/{order.Id}/deliveries", null, Ct)).Content.ReadFromJsonAsync<Delivery>(Ct);
        var closed = await client.PostAsync($"/api/sales/orders/{order.Id}/close", null, Ct);
        closed.IsSuccessStatusCode.Should().BeTrue(await closed.Content.ReadAsStringAsync(Ct));
        (await closed.Content.ReadFromJsonAsync<Doc>(Ct))!.Status.Should().Be("Closed");
        var after = await StockOf(client, "HUF-MIR5-12");
        after.Reserved.Should().Be(before.Reserved);
        after.OnHand.Should().Be(before.OnHand - 1);
        (await client.GetFromJsonAsync<Delivery>($"/api/sales/deliveries/{rest!.Id}", Ct))!.Status.Should().Be("Cancelled");
        (await client.PostAsync($"/api/sales/orders/{order.Id}/deliveries", null, Ct)).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        // Invoicing what was delivered keeps the order closed.
        var invoice = await (await client.PostAsJsonAsync("/api/sales/invoices/from-deliveries", new { deliveryIds = new[] { first.Id } }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        (await client.PostAsync($"/api/sales/invoices/{invoice!.Id}/issue", null, Ct)).EnsureSuccessStatusCode();
        (await client.GetFromJsonAsync<Doc>($"/api/sales/orders/{order.Id}", Ct))!.Status.Should().Be("Closed");
    }

    [Fact]
    public async Task Issuing_an_invoice_recomputes_a_due_date_taken_from_the_payment_terms()
    {
        var client = await factory.LoginAsync();
        var customer = (await client.GetFromJsonAsync<Page<Customer>>("/api/partners/customers?type=Clinic", Ct))!.Items[0];
        var variant = await StockTests.VariantAsync(client, "HAR-DES-1L");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var draftDate = today.AddDays(-20);
        var lines = new[] { new { variantId = variant.VariantId, quantity = 1m, unitPriceHt = 100m, discountPercent = 0m } };

        Domain.Settings.PaymentTerm? term;
        int defaultDays;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var tenantId = await db.Tenants.Where(t => t.Slug == "demo").Select(t => t.Id).FirstAsync(Ct);
            using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(tenantId);
            term = await db.Customers.Where(c => c.Id == customer.Id).Select(c => c.PaymentTerm).FirstOrDefaultAsync(Ct);
            defaultDays = (await Application.Accounting.AccountingSettingsLoader.LoadAsync(db, Ct)).DefaultPaymentDays;
        }

        // Without a payment term the invoice falls back to the default delay setting (law 69-21).
        DateOnly Due(DateOnly from) => term?.DueDate(from) ?? from.AddDays(defaultDays);

        var fromTerms = await (await client.PostAsJsonAsync("/api/sales/invoices", new { customerId = customer.Id, documentDate = draftDate, lines }, Ct)).Content.ReadFromJsonAsync<Dated>(Ct);
        fromTerms!.DueDate.Should().Be(Due(draftDate));
        var issued = await (await client.PostAsync($"/api/sales/invoices/{fromTerms.Id}/issue", null, Ct)).Content.ReadFromJsonAsync<Dated>(Ct);
        issued!.DocumentDate.Should().Be(today);
        issued.DueDate.Should().Be(Due(today));

        // A due date typed on the draft is the user's decision: it is kept.
        var manual = await (await client.PostAsJsonAsync("/api/sales/invoices", new { customerId = customer.Id, documentDate = draftDate, dueDate = today.AddDays(3), lines }, Ct))
            .Content.ReadFromJsonAsync<Dated>(Ct);
        var issuedManual = await (await client.PostAsync($"/api/sales/invoices/{manual!.Id}/issue", null, Ct)).Content.ReadFromJsonAsync<Dated>(Ct);
        issuedManual!.DueDate.Should().Be(today.AddDays(3));
    }

    [Fact]
    public async Task A_sent_quote_past_its_validity_is_expired_until_extended()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(client);
        var customer = (await client.GetFromJsonAsync<Page<Customer>>("/api/partners/customers", Ct))!.Items[0];
        var variant = await StockTests.VariantAsync(client, "HAR-DES-1L");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var lines = new[] { new { variantId = variant.VariantId, quantity = 1m, unitPriceHt = 100m, discountPercent = 0m } };
        var quote = await (await client.PostAsJsonAsync("/api/sales/quotes", new { customerId = customer.Id, documentDate = today.AddDays(-40), validUntil = today.AddDays(-10), lines }, Ct))
            .Content.ReadFromJsonAsync<Dated>(Ct);
        (await client.PostAsJsonAsync($"/api/sales/quotes/{quote!.Id}/status", new { status = "Sent" }, Ct)).EnsureSuccessStatusCode();

        (await client.GetFromJsonAsync<Dated>($"/api/sales/quotes/{quote.Id}", Ct))!.Status.Should().Be("Expired");
        (await client.GetFromJsonAsync<Page<Dated>>("/api/sales/quotes?status=Expired&pageSize=200", Ct))!.Items.Should().Contain(q => q.Id == quote.Id);
        (await client.GetFromJsonAsync<Page<Dated>>("/api/sales/quotes?status=Sent&pageSize=200", Ct))!.Items.Should().NotContain(q => q.Id == quote.Id);
        var convert = await client.PostAsJsonAsync($"/api/sales/quotes/{quote.Id}/convert", new { warehouseId = main.Id }, Ct);
        (await convert.Content.ReadAsStringAsync(Ct)).Should().Contain("QUOTE_EXPIRED");
        (await (await client.PostAsJsonAsync($"/api/sales/quotes/{quote.Id}/status", new { status = "Accepted" }, Ct)).Content.ReadAsStringAsync(Ct)).Should().Contain("QUOTE_EXPIRED");

        var extended = await (await client.PutAsJsonAsync($"/api/sales/quotes/{quote.Id}", new { customerId = customer.Id, documentDate = today.AddDays(-40), validUntil = today.AddDays(10), lines }, Ct))
            .Content.ReadFromJsonAsync<Dated>(Ct);
        extended!.Status.Should().Be("Sent");
        (await client.PostAsJsonAsync($"/api/sales/quotes/{quote.Id}/convert", new { warehouseId = main.Id }, Ct)).EnsureSuccessStatusCode();
    }
}
