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
}
