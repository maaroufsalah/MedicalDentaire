using System.Text.Json.Nodes;
using FluentAssertions;
using MedicalDentaire.IntegrationTests.Infrastructure;
using static MedicalDentaire.IntegrationTests.Core.Api;

namespace MedicalDentaire.IntegrationTests.Core;

/// <summary>Stock operations end to end: adjustment, transfer, inventory count, lot recall and blocking.</summary>
[Collection(CoreCollection.Name)]
public sealed class StockJourneyTests(ApiFactory factory)
{
    [Fact]
    public async Task Adjustment_transfer_count_and_recall_keep_levels_movements_and_journal_consistent()
    {
        var api = new Api(await factory.LoginAsync());
        var (main, shelf) = await api.WarehouseAsync("CAS");
        var branchWarehouse = (await api.Get("/api/stock/warehouses")).AsArray().Single(w => S(w!, "code") == "RBA")!;
        var branch = G(branchWarehouse, "id");
        var branchShelf = G(branchWarehouse["locations"]![0]!, "id");
        var (variant, sku) = await api.NewProductAsync("JK-CMP");
        var lot = "K-" + sku;

        // 1. Adjustment +12: one entry movement, numbered AJ, logged Draft → Validated.
        var entry = await api.AdjustAsync(main, shelf, variant, 12, lot, new DateOnly(2030, 1, 31));
        var adjSeq = Seq(S(entry, "number"), "AJ");
        await api.AssertStatusLoggedAsync("stock-adjustments", G(entry, "id"), "Draft", "Validated");
        (await api.MovementsAsync(S(entry, "number"))).Select(m => (D(m, "quantity"), m["from"] == null)).Should().Equal((12m, true));
        (await api.LevelAsync(sku)).Should().BeEquivalentTo(new { OnHand = 12m, Reserved = 0m, Available = 12m });

        // 2. Transfer 5 to the branch: one exit and one entry, total stock unchanged.
        var lotId = G((await api.Get($"/api/stock/lots?variantId={variant}"))["items"]![0]!, "id");
        var transfer = await api.Post("/api/stock/transfers", new
        {
            fromWarehouseId = main, toWarehouseId = branch, date = Today, status = "Draft",
            lines = new[] { new { variantId = variant, fromLocationId = shelf, toLocationId = branchShelf, lotId, quantity = 5m, serials = Array.Empty<string>() } },
        });
        var transferred = await api.Post($"/api/stock/transfers/{G(transfer, "id")}/validate");
        Seq(S(transferred, "number"), "TR");
        var moved = (await api.MovementsAsync(S(transferred, "number"))).Single();
        D(moved, "quantity").Should().Be(5);
        S(moved, "from").Should().StartWith("CAS");
        S(moved, "to").Should().StartWith("RBA");
        (await api.LevelAsync(sku)).OnHand.Should().Be(12);
        (await api.Get($"/api/stock/levels/{variant}?warehouseId={branch}")).AsArray().Sum(d => D(d!, "onHand")).Should().Be(5);
        await api.AssertStatusLoggedAsync("stock-transfers", G(transfer, "id"), "Draft", "Validated");

        // 3. Partial count at the branch finds 4: a loss of 1 is posted by the count.
        var count = await api.Post("/api/stock/counts", new { warehouseId = branch, scope = "Partial" });
        Seq(S(count, "number"), "INV");
        await api.Post($"/api/stock/counts/{G(count, "id")}/lines", new { variantId = variant, locationId = branchShelf, lotNumber = lot, quantity = 4m, replace = true });
        var counted = await api.Post($"/api/stock/counts/{G(count, "id")}/validate");
        S(counted, "status").Should().Be("Validated");
        (await api.MovementsAsync(S(counted, "number"))).Select(m => (D(m, "quantity"), m["to"] == null)).Should().Equal((1m, true));
        (await api.LevelAsync(sku)).OnHand.Should().Be(11);
        await api.AssertStatusLoggedAsync("inventories", G(count, "id"), "Open", "Validated");

        // 4. Recall: where the lot is, then block it. A blocked lot never leaves for a customer; the recall itself
        // (destruction or return to the supplier by adjustment) still takes it out of stock.
        var recall = (await api.Get($"/api/stock/recall?code={lot}")).AsArray().Single()!;
        Items(recall, "remaining").Sum(r => D(r, "onHand")).Should().Be(11);
        await api.Put($"/api/stock/lots/{lotId}/status", new { status = "Blocked" });
        S((await api.Get($"/api/stock/lots?variantId={variant}"))["items"]![0]!, "status").Should().Be("Blocked");
        await api.AssertStatusLoggedAsync("stock-adjustments", G(entry, "id"), "Draft", "Validated");
        var order = await api.Post("/api/sales/orders", new
        {
            customerId = await api.NewCustomerAsync("Clinique rappel"), warehouseId = main, documentDate = Today,
            lines = new[] { new { variantId = variant, quantity = 1m, unitPriceHt = 10m, discountPercent = 0m } },
        });
        var confirmed = await api.RawPost($"/api/sales/orders/{G(order, "id")}/confirm");
        if (confirmed.IsSuccessStatusCode)
        {
            var delivery = await api.RawPost($"/api/sales/orders/{G(order, "id")}/deliveries");
            if (delivery.IsSuccessStatusCode)
            {
                var deliveryId = G(await Ok(delivery), "id");
                (await api.RawPost($"/api/sales/deliveries/{deliveryId}/validate")).IsSuccessStatusCode.Should().BeFalse("a blocked lot cannot be delivered");
            }
        }

        (await api.LevelAsync(sku)).OnHand.Should().Be(11, "nothing of the blocked lot left for a customer");
        var destroyed = await api.AdjustAsync(main, shelf, variant, -7, lot, null);
        Seq(S(destroyed, "number"), "AJ").Should().BeGreaterThan(adjSeq);
        (await api.LevelAsync(sku)).OnHand.Should().Be(4);
        (await api.LotOnHandAsync(variant, lot)).Should().Be(4, "the 4 counted at the branch remain, still blocked");
    }
}
