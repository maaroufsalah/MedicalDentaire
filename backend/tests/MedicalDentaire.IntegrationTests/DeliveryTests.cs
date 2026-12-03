using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class DeliveryTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed record Option(Guid Id, string Label);
    internal sealed record Shipment(Guid Id, string Number, string Status, decimal CodAmount, decimal SuggestedCodAmount, decimal? CollectedAmount, Guid? CodRemittanceId,
        List<SalesTests.Doc> Invoices, List<NoteRef> DeliveryNotes);
    internal sealed record NoteRef(Guid Id, string Status);
    internal sealed record RemittanceLine(Guid ShipmentId, decimal Expected, decimal CarrierFee, decimal Remitted, decimal Difference, Guid? PaymentId);
    internal sealed record Remittance(Guid Id, string Status, decimal ExpectedTotal, decimal RemittedTotal, List<RemittanceLine> Lines);
    internal sealed record StoredFile(Guid Id);

    /// <summary>Order → validated delivery note (→ issued invoice when asked) for 2 units of a lot-tracked item.</summary>
    private static async Task<(Guid DeliveryId, Guid OrderId, SalesTests.Doc? Invoice)> DeliveredAsync(HttpClient client, bool invoice)
    {
        var (main, _) = await StockTests.WarehousesAsync(client);
        var customer = (await client.GetFromJsonAsync<SalesTests.Page<SalesTests.Customer>>("/api/partners/customers?type=Clinic", Ct))!.Items[0];
        var variant = await StockTests.VariantAsync(client, "HAR-CMP-1010");
        var order = await (await client.PostAsJsonAsync("/api/sales/orders", new
        {
            customerId = customer.Id, warehouseId = main.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { variantId = variant.VariantId, quantity = 2m, unitPriceHt = 50m, discountPercent = 0m } },
        }, Ct)).Content.ReadFromJsonAsync<SalesTests.Doc>(Ct);
        (await client.PostAsync($"/api/sales/orders/{order!.Id}/confirm", null, Ct)).EnsureSuccessStatusCode();
        var delivery = await (await client.PostAsync($"/api/sales/orders/{order.Id}/deliveries", null, Ct)).Content.ReadFromJsonAsync<SalesTests.Delivery>(Ct);
        (await client.PostAsync($"/api/sales/deliveries/{delivery!.Id}/validate", null, Ct)).EnsureSuccessStatusCode();
        if (!invoice) return (delivery.Id, order.Id, null);
        var draft = await (await client.PostAsJsonAsync("/api/sales/invoices/from-deliveries", new { deliveryIds = new[] { delivery.Id } }, Ct)).Content.ReadFromJsonAsync<SalesTests.Doc>(Ct);
        var issued = await (await client.PostAsync($"/api/sales/invoices/{draft!.Id}/issue", null, Ct)).Content.ReadFromJsonAsync<SalesTests.Doc>(Ct);
        return (delivery.Id, order.Id, issued);
    }

    private static object Input(Guid driverId) => new
    {
        mode = "Driver", driverId, addressLine1 = "12 rue des Orangers", city = "Casablanca", contactPhone = "0600000000",
        scheduledDate = DateOnly.FromDateTime(DateTime.UtcNow), timeSlot = "Morning", parcels = 1, deliveryFee = 0m, feeBillable = false,
    };

    [Fact]
    public async Task Driver_delivers_collects_cash_and_the_remittance_pays_the_invoice()
    {
        var admin = await factory.LoginAsync();
        var (deliveryId, _, invoice) = await DeliveredAsync(admin, invoice: true);
        invoice!.TotalTtc.Should().Be(120m); // 2 × 50 HT + 20 % VAT
        var driver = (await admin.GetFromJsonAsync<List<Option>>("/api/deliveries/drivers", Ct))!.Single(d => d.Label == "Livreur Démo");

        var created = await admin.PostAsJsonAsync("/api/deliveries/shipments", new { deliveryNoteIds = new[] { deliveryId }, shipment = Input(driver.Id) }, Ct);
        created.StatusCode.Should().Be(HttpStatusCode.OK, await created.Content.ReadAsStringAsync(Ct));
        var shipment = (await created.Content.ReadFromJsonAsync<Shipment>(Ct))!;
        shipment.CodAmount.Should().Be(120m, "default = open balance of the invoice");
        (await admin.PostAsJsonAsync("/api/deliveries/shipments", new { deliveryNoteIds = new[] { deliveryId }, shipment = Input(driver.Id) }, Ct))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest, "a delivery note travels in one active shipment");
        (await admin.PostAsJsonAsync($"/api/deliveries/shipments/{shipment.Id}/status", new { status = "Ready" }, Ct)).EnsureSuccessStatusCode();

        var livreur = await factory.LoginAsync("livreur@demo.ma");
        (await livreur.GetAsync($"/api/deliveries/shipments/{shipment.Id}", Ct)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await livreur.PostAsync($"/api/deliveries/my-route/{shipment.Id}/start", null, Ct)).EnsureSuccessStatusCode();
        using var form = new MultipartFormDataContent { { new ByteArrayContent(Convert.FromBase64String(TinyPng)) { Headers = { ContentType = new("image/png") } }, "file", "signature.png" } };
        var signature = await (await livreur.PostAsync("/api/files", form, Ct)).Content.ReadFromJsonAsync<StoredFile>(Ct);
        var delivered = await livreur.PostAsJsonAsync($"/api/deliveries/my-route/{shipment.Id}/deliver", new
        {
            receiverName = "Dr Benali", signatureFileId = signature!.Id, collectedAmount = 120m, collectedMethod = "Cash",
        }, Ct);
        delivered.StatusCode.Should().Be(HttpStatusCode.OK, await delivered.Content.ReadAsStringAsync(Ct));
        (await livreur.GetAsync($"/api/deliveries/my-route/pdf", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);

        var remittance = (await (await admin.PostAsJsonAsync("/api/deliveries/remittances", new { mode = "Driver", driverId = driver.Id }, Ct)).Content.ReadFromJsonAsync<Remittance>(Ct))!;
        var line = remittance.Lines.Single(l => l.ShipmentId == shipment.Id);
        line.Expected.Should().Be(120m);
        line.Remitted.Should().Be(120m);
        var validated = await admin.PostAsync($"/api/deliveries/remittances/{remittance.Id}/validate", null, Ct);
        validated.StatusCode.Should().Be(HttpStatusCode.OK, await validated.Content.ReadAsStringAsync(Ct));
        (await validated.Content.ReadFromJsonAsync<Remittance>(Ct))!.Lines.Should().OnlyContain(l => l.PaymentId != null);
        (await admin.GetFromJsonAsync<SalesTests.Doc>($"/api/sales/invoices/{invoice.Id}", Ct))!.Balance.Should().Be(0);
        (await admin.GetAsync($"/api/documents/shipment/{shipment.Id}/pdf?lang=ar", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Failed_shipment_returns_the_goods_and_reopens_the_order()
    {
        var admin = await factory.LoginAsync();
        var before = (await admin.GetFromJsonAsync<SalesTests.Page<SalesTests.Stock>>("/api/stock/levels?q=HAR-CMP-1010", Ct))!.Items.Single();
        var (deliveryId, orderId, _) = await DeliveredAsync(admin, invoice: false);
        var driver = (await admin.GetFromJsonAsync<List<Option>>("/api/deliveries/drivers", Ct))!.Single(d => d.Label == "Livreur Démo");
        var shipment = (await (await admin.PostAsJsonAsync("/api/deliveries/shipments", new { deliveryNoteIds = new[] { deliveryId }, shipment = Input(driver.Id) }, Ct))
            .Content.ReadFromJsonAsync<Shipment>(Ct))!;
        shipment.CodAmount.Should().Be(120m, "not invoiced: order price TTC of the delivered quantities");
        foreach (var status in new[] { "Ready", "InTransit" })
        {
            (await admin.PostAsJsonAsync($"/api/deliveries/shipments/{shipment.Id}/status", new { status }, Ct)).EnsureSuccessStatusCode();
        }

        (await admin.PostAsJsonAsync($"/api/deliveries/shipments/{shipment.Id}/status", new { status = "Failed" }, Ct)).StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await admin.PostAsJsonAsync($"/api/deliveries/shipments/{shipment.Id}/status", new { status = "Failed", note = "Cabinet fermé" }, Ct)).EnsureSuccessStatusCode();
        var returned = await admin.PostAsJsonAsync($"/api/deliveries/shipments/{shipment.Id}/return", new { note = (string?)null }, Ct);
        returned.StatusCode.Should().Be(HttpStatusCode.OK, await returned.Content.ReadAsStringAsync(Ct));
        (await returned.Content.ReadFromJsonAsync<Shipment>(Ct))!.DeliveryNotes.Should().OnlyContain(n => n.Status == "Returned");

        var after = (await admin.GetFromJsonAsync<SalesTests.Page<SalesTests.Stock>>("/api/stock/levels?q=HAR-CMP-1010", Ct))!.Items.Single();
        after.OnHand.Should().Be(before.OnHand, "the goods are back in stock");
        after.Reserved.Should().Be(before.Reserved + 2, "the reopened order holds its stock again");
        (await admin.GetFromJsonAsync<SalesTests.Doc>($"/api/sales/orders/{orderId}", Ct))!.Status.Should().Be("Confirmed");
    }

    private const string TinyPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=";
}
