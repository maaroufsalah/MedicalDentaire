using MedicalDentaire.Application.Stock;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Persistence.Seeding;

public sealed partial class DemoSeeder
{
    private async partial Task SeedOperationsAsync(CancellationToken cancellationToken)
    {
        await SeedWarehousesAsync(cancellationToken);
        await SeedDocumentsAsync(cancellationToken);
    }

    /// <summary>Purchases, receipts and sales: appended by their modules.</summary>
    private partial Task SeedDocumentsAsync(CancellationToken cancellationToken);

    private async Task SeedWarehousesAsync(CancellationToken ct)
    {
        if (await db.Warehouses.AnyAsync(ct)) return;
        var main = MainWarehouse();
        var rabat = new Warehouse { Code = "RBA", Name = "Agence Rabat", Address = "Hay Riad, Rabat" };
        rabat.Locations.Add(new Location { Code = "STOCK", Name = "Stock agence", IsDefault = true });
        db.Warehouses.AddRange(main, rabat);
        await db.SaveChangesAsync(ct);
    }

    /// <summary>Default warehouse « Dépôt Casablanca »: receiving dock, default shelf A-01, two more shelves and the quarantine.</summary>
    private static Warehouse MainWarehouse()
    {
        var main = new Warehouse { Code = "CAS", Name = "Dépôt Casablanca", Address = "Zone industrielle, Casablanca", IsDefault = true };
        main.Locations.AddRange(
        [
            new Location { Code = "QUAI", Name = "Quai de réception", Kind = LocationKind.Receiving },
            new Location { Code = "A-01", Name = "Allée A, étagère 1", IsDefault = true },
            new Location { Code = "A-02", Name = "Allée A, étagère 2" },
            new Location { Code = "B-01", Name = "Allée B, étagère 1" },
            new Location { Code = "QUAR", Name = "Quarantaine", Kind = LocationKind.Quarantine },
        ]);
        return main;
    }
}
