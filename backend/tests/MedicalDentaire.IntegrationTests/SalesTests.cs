using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;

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

    private static async Task<Stock> StockOf(HttpClient c, string sku) => (await c.GetFromJsonAsync<Page<Stock>>($"/api/stock/levels?q={sku}", Ct))!.Items.Single();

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
        (await client.PostAsync($"/api/sales/orders/{order.Id}/cancel", null, Ct)).EnsureSuccessStatusCode();
        (await StockOf(client, "HUF-MIR5-12")).Reserved.Should().Be(before.Reserved);
    }
}
