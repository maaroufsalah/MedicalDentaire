using MedicalDentaire.Application.Purchasing;
using MedicalDentaire.Domain.Purchasing;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Persistence.Seeding;

public sealed partial class DemoSeeder
{
    private async partial Task SeedDocumentsAsync(CancellationToken cancellationToken)
    {
        await SeedPurchasesAsync(cancellationToken);
        await SeedSalesAsync(cancellationToken);
        await SeedDeliveriesAsync(cancellationToken);
    }

    /// <summary>Sales documents and cash: appended by the sales module.</summary>
    private partial Task SeedSalesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Opening stock through the real purchasing flow (order → receipt by scan → validation), so the demo
    /// data carries lots, expiries, serials and average costs exactly like production data would.
    /// </summary>
    private async Task SeedPurchasesAsync(CancellationToken ct)
    {
        if (await db.PurchaseOrders.AnyAsync(ct)) return;
        var warehouse = await db.Warehouses.FirstAsync(w => w.IsDefault, ct);
        var shelf = await db.Locations.FirstAsync(l => l.WarehouseId == warehouse.Id && l.Code == "A-01", ct);
        var suppliers = await db.Suppliers.ToDictionaryAsync(s => s.Name.Split(' ')[0], s => s.Id, ct);
        var variants = await db.Variants.Include(v => v.Product).ToListAsync(ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var bySupplier = variants.GroupBy(v => v.Product!.Manufacturer switch
        {
            "Septodont" => "Septodont",
            "3M" or "Dentsply Sirona" => "3M",
            "Omron" => "Omron",
            _ => "Hartmann",
        });

        var serial = 1;
        foreach (var group in bySupplier)
        {
            var order = await dispatcher.Send(new SavePurchaseOrder(null, suppliers[group.Key], warehouse.Id, today.AddDays(-20), today.AddDays(-10), "Commande d'ouverture",
                group.Select(v => new LineInput(null, v.Id, v.Product!.TrackSerials ? 5 : 60, v.PurchasePrice, 0)).ToList()), ct);
            await dispatcher.Send(new ChangePurchaseOrderStatus(order.Id, PurchaseOrderStatus.Confirmed), ct);
            var receipt = await dispatcher.Send(new CreateReceipt(order.Id, null, null, "BL-" + group.Key.ToUpperInvariant() + "-001"), ct);
            foreach (var line in receipt.Lines)
            {
                var v = variants.First(x => x.Id == line.VariantId);
                // A short-dated lot on gloves and compresses so the expiry alerts have something to show.
                var expiry = v.Sku.StartsWith("MED-GNT", StringComparison.Ordinal) ? today.AddDays(25)
                    : v.Sku == "HAR-CMP-1010" ? today.AddDays(70) : today.AddMonths(18);
                var serials = v.Product!.TrackSerials ? Enumerable.Range(0, (int)line.ExpectedQuantity).Select(_ => $"SN{today:yyMM}{serial++:D5}").ToList() : [];
                await dispatcher.Send(new UpdateReceiptLine(receipt.Id, line.Id, line.ExpectedQuantity, 0,
                    v.Product.TrackLots ? $"L{today:yyMM}-{v.Sku[..3]}{line.ExpectedQuantity:0}" : null, v.Product.TrackExpiry ? expiry : null,
                    shelf.Id, DiscrepancyType.None, null, null, serials, line.UnitCost), ct);
            }

            await dispatcher.Send(new ValidateReceipt(receipt.Id), ct);
        }

        // One confirmed order still to receive: the reception screen can be tried on it right away.
        var pending = variants.Where(v => v.Product!.Manufacturer == "Septodont" || v.Sku.StartsWith("3M-Z250", StringComparison.Ordinal)).ToList();
        var next = await dispatcher.Send(new SavePurchaseOrder(null, suppliers["Septodont"], warehouse.Id, today.AddDays(-2), today.AddDays(3), "Réassort",
            pending.Select(v => new LineInput(null, v.Id, 24, v.PurchasePrice * 1.03m, 5)).ToList()), ct);
        await dispatcher.Send(new ChangePurchaseOrderStatus(next.Id, PurchaseOrderStatus.Confirmed), ct);
    }
}
