using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class PurchasingTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed record Line(Guid Id, Guid VariantId, string Sku, decimal ExpectedQuantity, decimal ReceivedQuantity, string? LotNumber, Guid LocationId, decimal UnitCost, string DiscrepancyType);
    internal sealed record Receipt(Guid Id, string Number, string Status, List<Line> Lines);
    internal sealed record Validated(Receipt Receipt, List<Label> Labels);
    internal sealed record Label(Guid VariantId, decimal Quantity, string? LotNumber);
    internal sealed record Order(Guid Id, string Number, string Status, List<OrderLine> Lines);
    internal sealed record OrderLine(Guid Id, Guid VariantId, decimal Quantity, decimal Processed);
    internal sealed record Row(Guid Id, string Number, string Status);
    internal sealed record Page<T>(List<T> Items);
    internal sealed record Supplier(Guid Id, string Name);
    internal sealed record Stock(Guid VariantId, decimal OnHand, decimal AverageCost);

    private static async Task<Guid> SupplierAsync(HttpClient c) => (await c.GetFromJsonAsync<Page<Supplier>>("/api/partners/suppliers?q=Septodont", Ct))!.Items[0].Id;

    [Fact]
    public async Task Partial_receipt_by_scan_updates_stock_average_cost_and_order_status()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(client);
        var variant = await StockTests.VariantAsync(client, "SEP-AIG30C");
        var before = (await client.GetFromJsonAsync<Page<Stock>>("/api/stock/levels?q=SEP-AIG30C", Ct))!.Items.Single();

        var order = await (await client.PostAsJsonAsync("/api/purchasing/orders", new
        {
            supplierId = await SupplierAsync(client), warehouseId = main.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { variantId = variant.VariantId, quantity = 10m, unitPriceHt = 100m, discountPercent = 10m } },
        }, Ct)).Content.ReadFromJsonAsync<Order>(Ct);
        (await client.PostAsJsonAsync($"/api/purchasing/orders/{order!.Id}/status", new { status = "Confirmed" }, Ct)).EnsureSuccessStatusCode();

        var receipt = await (await client.PostAsJsonAsync("/api/purchasing/receipts", new { purchaseOrderId = order.Id }, Ct)).Content.ReadFromJsonAsync<Receipt>(Ct);
        receipt!.Lines.Single().UnitCost.Should().Be(90m); // net of the 10 % discount

        // Two scans of a GS1 lot, then four more units: 6 received out of 10.
        var lot = "GS-" + Guid.NewGuid().ToString("N")[..6];
        for (var i = 0; i < 2; i++)
        {
            (await client.PostAsJsonAsync($"/api/purchasing/receipts/{receipt.Id}/scan", new { variantId = variant.VariantId, lotNumber = lot, expiryDate = "2029-06-30" }, Ct)).EnsureSuccessStatusCode();
        }

        var scanned = await (await client.PostAsJsonAsync($"/api/purchasing/receipts/{receipt.Id}/scan", new { variantId = variant.VariantId, quantity = 4m, lotNumber = lot }, Ct)).Content.ReadFromJsonAsync<Receipt>(Ct);
        scanned!.Lines.Single().ReceivedQuantity.Should().Be(6);

        var validated = await (await client.PostAsync($"/api/purchasing/receipts/{receipt.Id}/validate", null, Ct)).Content.ReadFromJsonAsync<Validated>(Ct);
        validated!.Receipt.Lines.Single().DiscrepancyType.Should().Be("Missing");
        validated.Labels.Single().Quantity.Should().Be(6);

        var after = (await client.GetFromJsonAsync<Page<Stock>>("/api/stock/levels?q=SEP-AIG30C", Ct))!.Items.Single();
        after.OnHand.Should().Be(before.OnHand + 6);
        var expectedCost = Math.Round(((before.OnHand * before.AverageCost) + (6 * 90m)) / (before.OnHand + 6), 4);
        after.AverageCost.Should().Be(expectedCost);

        var refreshed = await client.GetFromJsonAsync<Order>($"/api/purchasing/orders/{order.Id}", Ct);
        refreshed!.Status.Should().Be("PartiallyReceived");
        refreshed.Lines.Single().Processed.Should().Be(6);
    }

    [Fact]
    public async Task Receiving_without_order_needs_the_dedicated_permission()
    {
        var warehouse = await factory.LoginAsync("magasin@demo.ma");
        var (main, _) = await StockTests.WarehousesAsync(warehouse);
        var supplier = await SupplierAsync(await factory.LoginAsync());
        var refused = await warehouse.PostAsJsonAsync("/api/purchasing/receipts", new { supplierId = supplier, warehouseId = main.Id }, Ct);
        refused.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var admin = await factory.LoginAsync();
        var allowed = await admin.PostAsJsonAsync("/api/purchasing/receipts", new { supplierId = supplier, warehouseId = main.Id }, Ct);
        allowed.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Supplier_invoice_and_return_follow_the_receipt()
    {
        var client = await factory.LoginAsync();
        var receipts = (await client.GetFromJsonAsync<Page<Row>>("/api/purchasing/receipts?status=Validated&pageSize=50", Ct))!.Items;
        var receipt = await client.GetFromJsonAsync<Receipt>($"/api/purchasing/receipts/{receipts.Last().Id}", Ct);

        var invoice = await client.PostAsJsonAsync("/api/purchasing/invoices/from-receipts", new { receiptIds = new[] { receipt!.Id } }, Ct);
        invoice.EnsureSuccessStatusCode();
        var line = receipt.Lines.First(l => l.ReceivedQuantity > 1);
        var ret = await (await client.PostAsJsonAsync("/api/purchasing/returns", new
        {
            goodsReceiptId = receipt.Id, reason = "Emballage abîmé", lines = new[] { new { goodsReceiptLineId = line.Id, quantity = 1m, serials = Array.Empty<string>() } },
        }, Ct)).Content.ReadFromJsonAsync<Row>(Ct);
        var validated = await client.PostAsync($"/api/purchasing/returns/{ret!.Id}/validate", null, Ct);
        validated.StatusCode.Should().Be(HttpStatusCode.OK, await validated.Content.ReadAsStringAsync(Ct));
    }

    private static string Sku(string prefix) => prefix + "-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();

    internal static async Task<Guid> NewProductAsync(HttpClient client, string sku, bool serials = false)
    {
        (await client.PostAsJsonAsync("/api/catalog/products", await ProductTests.NewProductBody(client, sku, serials: serials), Ct)).EnsureSuccessStatusCode();
        return (await StockTests.VariantAsync(client, sku)).VariantId;
    }

    private static async Task<Receipt> ReceiptWithoutOrderAsync(HttpClient client, Guid warehouseId) =>
        (await (await client.PostAsJsonAsync("/api/purchasing/receipts", new { supplierId = await SupplierAsync(client), warehouseId }, Ct)).Content.ReadFromJsonAsync<Receipt>(Ct))!;

    private static async Task<Receipt> ScanAsync(HttpClient client, Guid receiptId, Guid variantId, decimal quantity, string? lot = null, string? serial = null) =>
        (await (await client.PostAsJsonAsync($"/api/purchasing/receipts/{receiptId}/scan", new { variantId, quantity, lotNumber = lot, expiryDate = lot is null ? null : "2030-12-31", serial }, Ct))
            .Content.ReadFromJsonAsync<Receipt>(Ct))!;

    private static Task<HttpResponseMessage> UpdateLineAsync(HttpClient client, Guid receiptId, Line line, decimal unitCost, decimal rejected = 0, string discrepancy = "None", string? reason = null) =>
        client.PutAsJsonAsync($"/api/purchasing/receipts/{receiptId}/lines/{line.Id}", new
        {
            receivedQuantity = line.ReceivedQuantity, rejectedQuantity = rejected, lotNumber = line.LotNumber, expiryDate = line.LotNumber is null ? null : "2030-12-31",
            locationId = line.LocationId, discrepancyType = discrepancy, discrepancyReason = reason, unitCost,
        }, Ct);

    [Fact]
    public async Task A_damaged_line_is_saved_without_reason_but_cannot_be_validated_without_one()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(client);
        var variant = await NewProductAsync(client, Sku("TST-DMG"));
        var receipt = await ReceiptWithoutOrderAsync(client, main.Id);
        var line = (await ScanAsync(client, receipt.Id, variant, 3, "L-DMG")).Lines.Single();

        // Saving the discrepancy first is what makes the reason field appear: it must not be refused.
        var saved = await UpdateLineAsync(client, receipt.Id, line, 100m, rejected: 1, discrepancy: "Damaged");
        saved.StatusCode.Should().Be(HttpStatusCode.OK, await saved.Content.ReadAsStringAsync(Ct));

        var refused = await client.PostAsync($"/api/purchasing/receipts/{receipt.Id}/validate", null, Ct);
        refused.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await refused.Content.ReadAsStringAsync(Ct)).Should().Contain("DISCREPANCY_REASON_REQUIRED");

        (await UpdateLineAsync(client, receipt.Id, line, 100m, rejected: 1, discrepancy: "Damaged", reason: "Carton écrasé")).EnsureSuccessStatusCode();
        var validated = await client.PostAsync($"/api/purchasing/receipts/{receipt.Id}/validate", null, Ct);
        validated.StatusCode.Should().Be(HttpStatusCode.OK, await validated.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task Receiving_the_same_order_twice_reopens_the_existing_draft()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(client);
        var variant = await NewProductAsync(client, Sku("TST-PO"));
        var order = await (await client.PostAsJsonAsync("/api/purchasing/orders", new
        {
            supplierId = await SupplierAsync(client), warehouseId = main.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { variantId = variant, quantity = 5m, unitPriceHt = 100m, discountPercent = 0m } },
        }, Ct)).Content.ReadFromJsonAsync<Order>(Ct);
        (await client.PostAsJsonAsync($"/api/purchasing/orders/{order!.Id}/status", new { status = "Confirmed" }, Ct)).EnsureSuccessStatusCode();

        var first = await (await client.PostAsJsonAsync("/api/purchasing/receipts", new { purchaseOrderId = order.Id }, Ct)).Content.ReadFromJsonAsync<Receipt>(Ct);
        var second = await (await client.PostAsJsonAsync("/api/purchasing/receipts", new { purchaseOrderId = order.Id }, Ct)).Content.ReadFromJsonAsync<Receipt>(Ct);
        second!.Id.Should().Be(first!.Id);
        var drafts = (await client.GetFromJsonAsync<Page<Row>>($"/api/purchasing/receipts?purchaseOrderId={order.Id}&status=Draft", Ct))!.Items;
        drafts.Should().ContainSingle();
    }

    [Fact]
    public async Task Average_cost_of_a_receipt_with_two_lots_of_the_same_variant_includes_both_lines()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(client);
        var sku = Sku("TST-CUMP");
        var variant = await NewProductAsync(client, sku);

        // Opening stock: 10 @ 100.
        var opening = await ReceiptWithoutOrderAsync(client, main.Id);
        var openingLine = (await ScanAsync(client, opening.Id, variant, 10, "L-0")).Lines.Single();
        (await UpdateLineAsync(client, opening.Id, openingLine, 100m)).EnsureSuccessStatusCode();
        (await client.PostAsync($"/api/purchasing/receipts/{opening.Id}/validate", null, Ct)).EnsureSuccessStatusCode();

        // One receipt, two lots: A = 10 @ 120, B = 20 @ 90.
        var receipt = await ReceiptWithoutOrderAsync(client, main.Id);
        await ScanAsync(client, receipt.Id, variant, 10, "L-A");
        var lines = (await ScanAsync(client, receipt.Id, variant, 20, "L-B")).Lines;
        (await UpdateLineAsync(client, receipt.Id, lines.Single(l => l.LotNumber == "L-A"), 120m)).EnsureSuccessStatusCode();
        (await UpdateLineAsync(client, receipt.Id, lines.Single(l => l.LotNumber == "L-B"), 90m)).EnsureSuccessStatusCode();
        var validated = await client.PostAsync($"/api/purchasing/receipts/{receipt.Id}/validate", null, Ct);
        validated.StatusCode.Should().Be(HttpStatusCode.OK, await validated.Content.ReadAsStringAsync(Ct));

        // (10 × 100 + 10 × 120 + 20 × 90) / 40 = 4000 / 40 = 100.
        var stock = (await client.GetFromJsonAsync<Page<Stock>>($"/api/stock/levels?q={sku}", Ct))!.Items.Single();
        stock.OnHand.Should().Be(40);
        stock.AverageCost.Should().Be(100m);
    }

    internal sealed record SerialReceiptLine(Guid Id, Guid VariantId, Guid LocationId, Guid? LotId, decimal AcceptedQuantity);
    internal sealed record SerialReceipt(Guid Id, List<SerialReceiptLine> Lines);

    [Fact]
    public async Task Supplier_return_of_serialised_items_sends_the_selected_serials()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await StockTests.WarehousesAsync(client);
        var variant = await NewProductAsync(client, Sku("TST-SN"), serials: true);
        var s1 = "SN-" + Guid.NewGuid().ToString("N")[..8];
        var s2 = "SN-" + Guid.NewGuid().ToString("N")[..8];

        var receipt = await ReceiptWithoutOrderAsync(client, main.Id);
        await ScanAsync(client, receipt.Id, variant, 1, serial: s1);
        await ScanAsync(client, receipt.Id, variant, 1, serial: s2);
        (await client.PostAsync($"/api/purchasing/receipts/{receipt.Id}/validate", null, Ct)).EnsureSuccessStatusCode();
        var line = (await client.GetFromJsonAsync<SerialReceipt>($"/api/purchasing/receipts/{receipt.Id}", Ct))!.Lines.Single();

        // The return dialog lists the serials still in stock where the line was put away.
        var url = $"/api/stock/serials?variantId={line.VariantId}&locationId={line.LocationId}";
        (await client.GetFromJsonAsync<List<string>>(url, Ct)).Should().BeEquivalentTo([s1, s2]);

        var ret = await (await client.PostAsJsonAsync("/api/purchasing/returns", new
        {
            goodsReceiptId = receipt.Id, reason = "Défectueux", lines = new[] { new { goodsReceiptLineId = line.Id, quantity = 1m, serials = new[] { s2 } } },
        }, Ct)).Content.ReadFromJsonAsync<Row>(Ct);
        var validated = await client.PostAsync($"/api/purchasing/returns/{ret!.Id}/validate", null, Ct);
        validated.StatusCode.Should().Be(HttpStatusCode.OK, await validated.Content.ReadAsStringAsync(Ct));
        (await client.GetFromJsonAsync<List<string>>(url, Ct)).Should().BeEquivalentTo([s1]);
    }
}
