using MedicalDentaire.Domain.Catalog;
using MedicalDentaire.Domain.Deliveries;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Persistence.Seeding;

public sealed partial class DemoSeeder
{
    /// <summary>Two fictitious carriers and the « Frais de livraison » service item used to invoice delivery fees.</summary>
    private async Task SeedDeliveriesAsync(CancellationToken ct)
    {
        // Soft-deleted carriers count (never recreate the demo ones), but only those of this tenant.
        if (!await db.Carriers.IgnoreQueryFilters([AppDbContext.SoftDeleteFilter]).AnyAsync(ct))
        {
            db.Carriers.AddRange(
                new Carrier
                {
                    Name = "Atlas Express", Phone = "0522 000 111", TrackingUrlTemplate = "https://suivi.atlas-express.example/{tracking}", DefaultFee = 35m,
                    CodCommissionPercent = 1.5m, CodCommissionFixed = 0m, CodCommissionMin = 10m,
                },
                new Carrier
                {
                    Name = "Rapide Colis", Phone = "0537 000 222", TrackingUrlTemplate = "https://rapide-colis.example/track?n={tracking}", DefaultFee = 30m,
                    CodCommissionPercent = 0m, CodCommissionFixed = 15m, CodCommissionMin = 0m,
                });
            await db.SaveChangesAsync(ct);
        }

        if (await db.DeliverySettings.AnyAsync(ct)) return;
        var variant = await db.Variants.FirstOrDefaultAsync(v => v.Sku == "FRAIS-LIV", ct);
        if (variant is null)
        {
            var vat20 = await db.TaxRates.FirstAsync(t => t.Rate == 20, ct);
            var unit = await db.Units.FirstAsync(u => u.Code == "PCE", ct);
            var category = await db.Categories.FirstOrDefaultAsync(c => c.Name == "Services", ct) ?? db.Categories.Add(new Category { Name = "Services", NameAr = "خدمات" }).Entity;

            // A service: no lot, no expiry, never stocked (invoice lines do not move stock).
            var product = new Product
            {
                Name = "Frais de livraison", NameAr = "مصاريف التسليم", Category = category, UnitId = unit.Id, TaxRateId = vat20.Id, TrackLots = false, TrackExpiry = false,
            };
            variant = new ProductVariant { Sku = "FRAIS-LIV", SalePrice = 30m };
            product.Variants.Add(variant);
            db.Products.Add(product);
            await db.SaveChangesAsync(ct);
        }

        db.DeliverySettings.Add(new DeliverySettings { FeeVariantId = variant.Id });
        await db.SaveChangesAsync(ct);
    }
}
