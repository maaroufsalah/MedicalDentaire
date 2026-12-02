using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Stock;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Stock;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class StockTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed record Location(Guid Id, string Code);
    internal sealed record Warehouse(Guid Id, string Code, List<Location> Locations);
    internal sealed record Page<T>(List<T> Items, int Total);
    internal sealed record VariantInfo(Guid VariantId, string Sku, bool TrackLots, bool TrackSerials);
    internal sealed record Doc(Guid Id, string Number, string Status);
    internal sealed record Detail(string Warehouse, string Location, string? LotNumber, decimal OnHand);
    internal sealed record Recall(string LotNumber, List<RecallStock> Remaining);
    internal sealed record RecallStock(string Warehouse, decimal OnHand);

    internal static async Task<(Warehouse Main, Warehouse Branch)> WarehousesAsync(HttpClient client)
    {
        var all = (await client.GetFromJsonAsync<List<Warehouse>>("/api/stock/warehouses", Ct))!;
        return (all.Single(w => w.Code == "CAS"), all.Single(w => w.Code == "RBA"));
    }

    internal static async Task<VariantInfo> VariantAsync(HttpClient client, string sku) =>
        (await client.GetFromJsonAsync<Page<VariantInfo>>($"/api/catalog/variants?q={sku}", Ct))!.Items.Single(v => v.Sku == sku);

    internal static async Task<Doc> AdjustAsync(HttpClient client, Guid warehouseId, Guid locationId, Guid variantId, decimal qty, string? lot, DateOnly? expiry, string[]? serials = null)
    {
        var body = new
        {
            warehouseId, date = DateOnly.FromDateTime(DateTime.UtcNow), reason = "Stock initial (test)", status = "Draft",
            lines = new[] { new { variantId, locationId, lotNumber = lot, expiryDate = expiry, quantity = qty, serials = serials ?? [] } },
        };
        var draft = await (await client.PostAsJsonAsync("/api/stock/adjustments", body, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        var response = await client.PostAsync($"/api/stock/adjustments/{draft!.Id}/validate", null, Ct);
        return response.IsSuccessStatusCode ? (await response.Content.ReadFromJsonAsync<Doc>(Ct))! : draft with { Status = "Error:" + await response.Content.ReadAsStringAsync(Ct) };
    }

    [Fact]
    public async Task Adjustment_transfer_count_and_recall_keep_stock_consistent()
    {
        var client = await factory.LoginAsync();
        var (main, branch) = await WarehousesAsync(client);
        var shelf = main.Locations.Single(l => l.Code == "A-01");
        var variant = await VariantAsync(client, "HAR-CMP-1010");
        var lot = "LT-" + Guid.NewGuid().ToString("N")[..6];

        (await AdjustAsync(client, main.Id, shelf.Id, variant.VariantId, 10, lot, new DateOnly(2030, 1, 31))).Status.Should().Be("Validated");

        // Taking more than available is refused.
        (await AdjustAsync(client, main.Id, shelf.Id, variant.VariantId, -50, lot, null)).Status.Should().Contain("INSUFFICIENT_STOCK");
        // A lot-tracked product cannot move without its lot.
        (await AdjustAsync(client, main.Id, shelf.Id, variant.VariantId, 5, null, null)).Status.Should().Contain("LOT_REQUIRED");

        var lotId = (await client.GetFromJsonAsync<Page<LotRow>>($"/api/stock/lots?q={lot}", Ct))!.Items.Single().Id;
        var transfer = new
        {
            fromWarehouseId = main.Id, toWarehouseId = branch.Id, date = DateOnly.FromDateTime(DateTime.UtcNow), status = "Draft",
            lines = new[] { new { variantId = variant.VariantId, fromLocationId = shelf.Id, toLocationId = branch.Locations[0].Id, lotId, quantity = 4m, serials = Array.Empty<string>() } },
        };
        var draft = await (await client.PostAsJsonAsync("/api/stock/transfers", transfer, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        (await client.PostAsync($"/api/stock/transfers/{draft!.Id}/validate", null, Ct)).EnsureSuccessStatusCode();

        var details = (await client.GetFromJsonAsync<List<Detail>>($"/api/stock/levels/{variant.VariantId}", Ct))!.Where(d => d.LotNumber == lot).ToList();
        details.Should().Contain(d => d.Location == "A-01" && d.OnHand == 6).And.Contain(d => d.Warehouse == "Agence Rabat" && d.OnHand == 4);

        // Cycle count at the branch finds 3 instead of 4: a loss of 1 is posted.
        var count = await (await client.PostAsJsonAsync("/api/stock/counts", new { warehouseId = branch.Id, scope = "Partial" }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        (await client.PostAsJsonAsync($"/api/stock/counts/{count!.Id}/lines", new { variantId = variant.VariantId, locationId = branch.Locations[0].Id, lotNumber = lot, quantity = 3m, replace = true }, Ct)).EnsureSuccessStatusCode();
        (await client.PostAsync($"/api/stock/counts/{count.Id}/validate", null, Ct)).EnsureSuccessStatusCode();

        var recall = (await client.GetFromJsonAsync<List<Recall>>($"/api/stock/recall?code={lot}", Ct))!.Single();
        recall.Remaining.Sum(r => r.OnHand).Should().Be(9);
        recall.Remaining.Should().Contain(r => r.Warehouse == "Agence Rabat" && r.OnHand == 3);
    }

    [Fact]
    public async Task Serialised_items_need_one_serial_per_unit()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await WarehousesAsync(client);
        var variant = await VariantAsync(client, "OMR-M3-TENS");
        var shelf = main.Locations.Single(l => l.Code == "A-02");
        (await AdjustAsync(client, main.Id, shelf.Id, variant.VariantId, 2, null, null, ["SN-1"])).Status.Should().Contain("SERIALS_REQUIRED");
        var s1 = "SN-" + Guid.NewGuid().ToString("N")[..8];
        var s2 = "SN-" + Guid.NewGuid().ToString("N")[..8];
        (await AdjustAsync(client, main.Id, shelf.Id, variant.VariantId, 2, null, null, [s1, s2])).Status.Should().Be("Validated");
        (await AdjustAsync(client, main.Id, shelf.Id, variant.VariantId, 1, null, null, [s1])).Status.Should().Contain("SERIAL_DUPLICATE");
    }

    [Fact]
    public async Task An_expired_lot_cannot_be_sold_and_the_journal_is_append_only()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await WarehousesAsync(client);
        var shelf = main.Locations.Single(l => l.Code == "B-01");
        var variant = await VariantAsync(client, "SEP-LID2-50");
        var lot = "OLD-" + Guid.NewGuid().ToString("N")[..6];
        (await AdjustAsync(client, main.Id, shelf.Id, variant.VariantId, 5, lot, new DateOnly(2020, 1, 1))).Status.Should().Be("Validated");

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenantId = await db.Tenants.Where(t => t.Slug == "demo").Select(t => t.Id).FirstAsync(Ct);
        using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(tenantId);
        var engine = scope.ServiceProvider.GetRequiredService<IStockEngine>();
        var sale = () => engine.PostAsync(new StockPosting(MovementType.Delivery, "Test", Guid.NewGuid(), "T-1",
            [new StockLine(variant.VariantId, 1, shelf.Id, null, LotNumber: lot)]), Ct);
        (await sale.Should().ThrowAsync<DomainException>()).Which.Code.Should().Be("LOT_EXPIRED");

        var tamper = () => db.Database.ExecuteSqlRawAsync("UPDATE stock_movements SET quantity = 999 WHERE source_document_number IS NOT NULL", Ct);
        await tamper.Should().ThrowAsync<Npgsql.PostgresException>();
    }

    [Fact]
    public async Task A_transfer_inside_one_warehouse_is_allowed_between_two_locations()
    {
        var client = await factory.LoginAsync();
        var (main, _) = await WarehousesAsync(client);
        var shelf = main.Locations.Single(l => l.Code == "A-01");
        var quarantine = main.Locations.Single(l => l.Code == "QUAR");
        var sku = "TST-QUAR-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var variant = await PurchasingTests.NewProductAsync(client, sku);
        (await AdjustAsync(client, main.Id, shelf.Id, variant, 5, "LQ-1", new DateOnly(2030, 1, 31))).Status.Should().Be("Validated");
        var lotId = (await client.GetFromJsonAsync<Page<LotRow>>($"/api/stock/lots?variantId={variant}", Ct))!.Items.Single().Id;

        object Body(Guid to) => new
        {
            fromWarehouseId = main.Id, toWarehouseId = main.Id, date = DateOnly.FromDateTime(DateTime.UtcNow), status = "Draft",
            lines = new[] { new { variantId = variant, fromLocationId = shelf.Id, toLocationId = to, lotId, quantity = 2m, serials = Array.Empty<string>() } },
        };

        var same = await client.PostAsJsonAsync("/api/stock/transfers", Body(shelf.Id), Ct);
        (await same.Content.ReadAsStringAsync(Ct)).Should().Contain("SAME_LOCATION");

        var draft = await (await client.PostAsJsonAsync("/api/stock/transfers", Body(quarantine.Id), Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        var validated = await client.PostAsync($"/api/stock/transfers/{draft!.Id}/validate", null, Ct);
        validated.StatusCode.Should().Be(HttpStatusCode.OK, await validated.Content.ReadAsStringAsync(Ct));
        var details = (await client.GetFromJsonAsync<List<Detail>>($"/api/stock/levels/{variant}", Ct))!;
        details.Should().Contain(d => d.Location == "A-01" && d.OnHand == 3).And.Contain(d => d.Location == "QUAR" && d.OnHand == 2);
    }

    internal sealed record CountLine(Guid VariantId, decimal ExpectedQty, decimal? CountedQty);
    internal sealed record Count(Guid Id, string Status, List<CountLine> Lines);

    [Fact]
    public async Task A_movement_during_a_full_count_is_not_counted_twice_as_a_loss()
    {
        var client = await factory.LoginAsync();
        var code = "IT" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        var warehouse = await (await client.PostAsJsonAsync("/api/stock/warehouses", new
        {
            code, name = "Inventaire " + code, isDefault = false, locations = new[] { new { code = "S-01", kind = "Storage", isDefault = true } },
        }, Ct)).Content.ReadFromJsonAsync<Warehouse>(Ct);
        var location = warehouse!.Locations.Single().Id;
        var variant = await PurchasingTests.NewProductAsync(client, "TST-CNT-" + code);

        // Book: 10. The full count opens and freezes the lines to count.
        (await AdjustAsync(client, warehouse.Id, location, variant, 10, "LC-1", new DateOnly(2030, 1, 31))).Status.Should().Be("Validated");
        var count = await (await client.PostAsJsonAsync("/api/stock/counts", new { warehouseId = warehouse.Id, scope = "Full" }, Ct)).Content.ReadFromJsonAsync<Count>(Ct);
        count!.Lines.Single().ExpectedQty.Should().Be(10);

        // During the count 3 units leave (delivery, breakage...); the counter then finds the 7 left on the shelf.
        (await AdjustAsync(client, warehouse.Id, location, variant, -3, "LC-1", null)).Status.Should().Be("Validated");
        (await client.PostAsJsonAsync($"/api/stock/counts/{count.Id}/lines", new { variantId = variant, locationId = location, lotNumber = "LC-1", quantity = 7m, replace = true }, Ct)).EnsureSuccessStatusCode();
        var validated = await (await client.PostAsync($"/api/stock/counts/{count.Id}/validate", null, Ct)).Content.ReadFromJsonAsync<Count>(Ct);

        // Expected = 10 (snapshot) - 3 (posted during the count) = 7 = counted: no loss, stock stays at 7 (not 4).
        validated!.Lines.Single().ExpectedQty.Should().Be(7);
        var details = (await client.GetFromJsonAsync<List<Detail>>($"/api/stock/levels/{variant}", Ct))!;
        details.Sum(d => d.OnHand).Should().Be(7);
    }

    internal sealed record LotRow(Guid Id, string LotNumber);
}
