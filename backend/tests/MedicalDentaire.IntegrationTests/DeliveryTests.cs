using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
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

    /// <summary>Order → validated delivery note (→ issued invoice when asked) for 2 units (by default) of a lot-tracked item.</summary>
    private static async Task<(Guid DeliveryId, Guid OrderId, SalesTests.Doc? Invoice)> DeliveredAsync(HttpClient client, bool invoice, decimal quantity = 2m, decimal unitPriceHt = 50m)
    {
        var (main, _) = await StockTests.WarehousesAsync(client);
        var customer = (await client.GetFromJsonAsync<SalesTests.Page<SalesTests.Customer>>("/api/partners/customers?type=Clinic", Ct))!.Items[0];
        var variant = await StockTests.VariantAsync(client, "HAR-CMP-1010");
        var order = await (await client.PostAsJsonAsync("/api/sales/orders", new
        {
            customerId = customer.Id, warehouseId = main.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { variantId = variant.VariantId, quantity, unitPriceHt, discountPercent = 0m } },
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

    internal sealed record Payment(Guid Id, string Number, decimal Amount, decimal Unallocated, decimal StampDuty, bool StampDutyChargedToCustomer);
    internal sealed record StampDutyRow(Guid PaymentId, string Number, decimal Amount, decimal StampDuty);
    internal sealed record StampDutyReport(SalesTests.Page<StampDutyRow> Rows);

    /// <summary>Turns the stamp duty (0,25 %, cent rounding, charged to the customer) on and returns the previous settings to restore.</summary>
    internal static async Task<JsonObject> EnableStampDutyAsync(HttpClient admin, bool chargedToCustomer = true)
    {
        var previous = (await admin.GetFromJsonAsync<JsonObject>("/api/accounting/settings", Ct))!;
        var next = previous.DeepClone().AsObject();
        next["stampDutyEnabled"] = true;
        next["stampDutyRate"] = 0.25m;
        next["stampDutyRounding"] = "Cent";
        next["stampDutyMinimum"] = null;
        next["stampDutyChargedToCustomer"] = chargedToCustomer;
        var saved = await admin.PutAsJsonAsync("/api/accounting/settings", next, Ct);
        saved.StatusCode.Should().Be(HttpStatusCode.OK, await saved.Content.ReadAsStringAsync(Ct));
        return previous;
    }

    [Fact]
    public async Task Cash_collected_by_a_driver_carries_the_stamp_duty_like_a_counter_payment()
    {
        var admin = await factory.LoginAsync();
        var previous = await EnableStampDutyAsync(admin);
        try
        {
            // 3 776,00 HT + 20 % VAT = 4 531,20 TTC; duty 0,25 % = 11,33 added on top → 4 542,53 to collect in cash.
            var (deliveryId, _, invoice) = await DeliveredAsync(admin, invoice: true, quantity: 1m, unitPriceHt: 3776m);
            invoice!.TotalTtc.Should().Be(4531.20m);
            var driver = (await admin.GetFromJsonAsync<List<Option>>("/api/deliveries/drivers", Ct))!.Single(d => d.Label == "Livreur Démo");
            var shipment = (await (await admin.PostAsJsonAsync("/api/deliveries/shipments", new { deliveryNoteIds = new[] { deliveryId }, shipment = Input(driver.Id) }, Ct))
                .Content.ReadFromJsonAsync<Shipment>(Ct))!;
            shipment.CodAmount.Should().Be(4542.53m, "the amount to collect in cash includes the duty charged to the customer");
            (await admin.PostAsJsonAsync($"/api/deliveries/shipments/{shipment.Id}/status", new { status = "Ready" }, Ct)).EnsureSuccessStatusCode();

            var livreur = await factory.LoginAsync("livreur@demo.ma");
            (await livreur.PostAsync($"/api/deliveries/my-route/{shipment.Id}/start", null, Ct)).EnsureSuccessStatusCode();
            using var form = new MultipartFormDataContent { { new ByteArrayContent(Convert.FromBase64String(TinyPng)) { Headers = { ContentType = new("image/png") } }, "file", "signature.png" } };
            var signature = await (await livreur.PostAsync("/api/files", form, Ct)).Content.ReadFromJsonAsync<StoredFile>(Ct);
            (await livreur.PostAsJsonAsync($"/api/deliveries/my-route/{shipment.Id}/deliver", new
            {
                receiverName = "Dr Benali", signatureFileId = signature!.Id, collectedAmount = 4542.53m, collectedMethod = "Cash",
            }, Ct)).EnsureSuccessStatusCode();

            var remittance = (await (await admin.PostAsJsonAsync("/api/deliveries/remittances", new { mode = "Driver", driverId = driver.Id }, Ct)).Content.ReadFromJsonAsync<Remittance>(Ct))!;
            var line = remittance.Lines.Single(l => l.ShipmentId == shipment.Id);
            line.Expected.Should().Be(4542.53m);
            line.Remitted.Should().Be(4542.53m);
            line.Difference.Should().Be(0m);
            var validated = await admin.PostAsync($"/api/deliveries/remittances/{remittance.Id}/validate", null, Ct);
            validated.StatusCode.Should().Be(HttpStatusCode.OK, await validated.Content.ReadAsStringAsync(Ct));
            var paymentId = (await validated.Content.ReadFromJsonAsync<Remittance>(Ct))!.Lines.Single(l => l.ShipmentId == shipment.Id).PaymentId!.Value;

            (await admin.GetFromJsonAsync<SalesTests.Doc>($"/api/sales/invoices/{invoice.Id}", Ct))!.Balance.Should().Be(0, "the invoice is fully paid");
            var payment = (await admin.GetFromJsonAsync<Payment>($"/api/payments/{paymentId}", Ct))!;
            payment.Amount.Should().Be(4531.20m, "the duty is kept apart from the amount allocated to the invoice");
            payment.Unallocated.Should().Be(0m, "the duty is not left as a customer advance");
            payment.StampDuty.Should().Be(11.33m);
            payment.StampDutyChargedToCustomer.Should().BeTrue();

            var today = DateTime.UtcNow;
            var report = (await admin.GetFromJsonAsync<StampDutyReport>($"/api/accounting/stamp-duty?year={today.Year}&month={today.Month}&pageSize=200", Ct))!;
            report.Rows.Items.Should().Contain(r => r.PaymentId == paymentId && r.StampDuty == 11.33m && r.Amount == 4531.20m);
        }
        finally
        {
            (await admin.PutAsJsonAsync("/api/accounting/settings", previous, Ct)).EnsureSuccessStatusCode();
        }
    }

    private const string TinyPng = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=";
}
