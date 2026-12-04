using MedicalDentaire.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Persistence.Seeding;

public sealed partial class DemoSeeder
{
    private async partial Task SeedExtensions(Guid tenantId, CancellationToken cancellationToken)
    {
        await SeedCatalogAsync(cancellationToken);
        await SeedModulesAsync(tenantId, cancellationToken);
    }

    /// <summary>Partners, stock and documents seeds are appended by their modules.</summary>
    private partial Task SeedModulesAsync(Guid tenantId, CancellationToken cancellationToken);

    private async Task SeedCatalogAsync(CancellationToken ct)
    {
        if (await db.Products.AnyAsync(ct)) return;

        var units = new Dictionary<string, UnitOfMeasure>
        {
            ["PCE"] = new() { Code = "PCE", Name = "Pièce" },
            ["BTE"] = new() { Code = "BTE", Name = "Boîte" },
            ["FL"] = new() { Code = "FL", Name = "Flacon" },
            ["SER"] = new() { Code = "SER", Name = "Seringue" },
        };
        db.Units.AddRange(units.Values);

        // The two top categories are shown on the public site (« Nos produits »), with a public description.
        var dental = new Category
        {
            Name = "Dentaire", NameAr = "طب الأسنان", IsVisibleOnSite = true, SiteOrder = 10,
            SiteDescription = "Anesthésie, composites, instruments : tout le consommable du cabinet dentaire.",
            SiteDescriptionAr = "التخدير، المواد المركبة، الأدوات: كل مستلزمات عيادة الأسنان.",
        };
        var medical = new Category
        {
            Name = "Médical", NameAr = "طبي", IsVisibleOnSite = true, SiteOrder = 20,
            SiteDescription = "Hygiène, stérilisation, diagnostic et consommables pour cliniques et cabinets.",
            SiteDescriptionAr = "النظافة، التعقيم، التشخيص والمستهلكات للمصحات والعيادات.",
        };
        var cats = new Dictionary<string, Category>
        {
            ["Anesthésie"] = new() { Name = "Anesthésie", NameAr = "التخدير", Parent = dental },
            ["Composites"] = new() { Name = "Composites", NameAr = "المواد المركبة", Parent = dental },
            ["Instruments"] = new() { Name = "Instruments", NameAr = "الأدوات", Parent = dental },
            ["Hygiène"] = new() { Name = "Hygiène & stérilisation", NameAr = "النظافة والتعقيم", Parent = medical },
            ["Consommables"] = new() { Name = "Consommables", NameAr = "المستهلكات", Parent = medical },
            ["Diagnostic"] = new() { Name = "Diagnostic", NameAr = "التشخيص", Parent = medical },
        };
        db.Categories.AddRange(dental, medical);
        db.Categories.AddRange(cats.Values);

        var brands = new[] { "Septodont", "3M", "Dentsply Sirona", "Hu-Friedy", "Omron", "Hartmann", "Medisafe" }
            .ToDictionary(n => n, n => new Brand { Name = n });
        db.Brands.AddRange(brands.Values);

        var vat20 = await db.TaxRates.FirstAsync(t => t.Rate == 20, ct);
        var vat7 = await db.TaxRates.FirstAsync(t => t.Rate == 7, ct);

        // Name, category, brand, unit, vat, purchase, sale, lots, expiry, serials, class, variants (suffix, label)
        var items = new (string Name, string Cat, string Brand, string Unit, decimal Vat, decimal Buy, decimal Sell, bool Lots, bool Exp, bool Serials, DeviceClass? Class, (string Sku, string? Label)[] Variants)[]
        {
            ("Articaïne 4% adrénaline 1/100 000 (50 cartouches)", "Anesthésie", "Septodont", "BTE", 7, 210m, 295m, true, true, false, DeviceClass.IIa, [("SEP-ART4-50", null)]),
            ("Lidocaïne 2% (50 cartouches)", "Anesthésie", "Septodont", "BTE", 7, 160m, 225m, true, true, false, DeviceClass.IIa, [("SEP-LID2-50", null)]),
            ("Aiguilles dentaires 30G courtes (100)", "Anesthésie", "Septodont", "BTE", 20, 75m, 110m, true, true, false, DeviceClass.IIa, [("SEP-AIG30C", null)]),
            ("Composite Filtek Z250 seringue 4 g", "Composites", "3M", "SER", 20, 240m, 340m, true, true, false, DeviceClass.IIa,
                [("3M-Z250-A2", "Teinte A2"), ("3M-Z250-A3", "Teinte A3"), ("3M-Z250-B2", "Teinte B2")]),
            ("Adhésif Single Bond Universal 5 ml", "Composites", "3M", "FL", 20, 520m, 690m, true, true, false, DeviceClass.IIa, [("3M-SBU-5", null)]),
            ("Davier supérieur molaires", "Instruments", "Hu-Friedy", "PCE", 20, 380m, 560m, false, false, true, DeviceClass.I, [("HUF-DAV-SUP", null)]),
            ("Miroir buccal n°5 (12)", "Instruments", "Hu-Friedy", "BTE", 20, 150m, 220m, false, false, false, DeviceClass.I, [("HUF-MIR5-12", null)]),
            ("Gants nitrile non poudrés (100)", "Consommables", "Medisafe", "BTE", 20, 45m, 69m, true, true, false, DeviceClass.I,
                [("MED-GNT-S", "Taille S"), ("MED-GNT-M", "Taille M"), ("MED-GNT-L", "Taille L")]),
            ("Compresses stériles 10x10 (50)", "Consommables", "Hartmann", "BTE", 20, 28m, 42m, true, true, false, DeviceClass.I, [("HAR-CMP-1010", null)]),
            ("Solution désinfectante surfaces 1 L", "Hygiène", "Hartmann", "FL", 20, 95m, 139m, true, true, false, null, [("HAR-DES-1L", null)]),
            ("Tensiomètre bras automatique", "Diagnostic", "Omron", "PCE", 20, 420m, 620m, false, false, true, DeviceClass.IIa, [("OMR-M3-TENS", null)]),
            ("Thermomètre infrarouge sans contact", "Diagnostic", "Omron", "PCE", 20, 190m, 290m, false, false, true, DeviceClass.IIa, [("OMR-THERM-IR", null)]),
        };

        long counter = 1000;
        foreach (var it in items)
        {
            var product = new Product
            {
                Name = it.Name, Category = cats[it.Cat], Brand = brands[it.Brand], Unit = units[it.Unit], TaxRateId = (it.Vat == 7 ? vat7 : vat20).Id,
                TrackLots = it.Lots, TrackExpiry = it.Exp, TrackSerials = it.Serials, DeviceClass = it.Class, Manufacturer = it.Brand,
                ManufacturerRef = it.Variants[0].Sku,
                // A few best-sellers highlighted on the public site.
                IsFeaturedOnSite = it.Variants[0].Sku is "SEP-ART4-50" or "3M-Z250-A2" or "HUF-DAV-SUP",
            };
            foreach (var (sku, label) in it.Variants)
            {
                // Supplier-style EAN-13 with the Moroccan GS1 prefix 611 and a valid check digit.
                var body = "611" + (counter++).ToString("D9", System.Globalization.CultureInfo.InvariantCulture);
                var variant = new ProductVariant
                {
                    Sku = sku, Name = label, PurchasePrice = it.Buy, SalePrice = it.Sell, AverageCost = it.Buy, MinStock = 5, MaxStock = 100,
                };
                variant.Barcodes.Add(new Barcode { Code = body + Ean.CheckDigit(body), Symbology = BarcodeSymbology.Ean13, Source = BarcodeSource.Supplier, IsPrimary = true });
                product.Variants.Add(variant);
            }

            db.Products.Add(product);
        }

        var retail = new PriceList { Code = "DETAIL", Name = "Détail", IsDefault = true };
        var reseller = new PriceList { Code = "REVENDEUR", Name = "Revendeur" };
        var wholesale = new PriceList { Code = "GROSSISTE", Name = "Grossiste" };
        db.PriceLists.AddRange(retail, reseller, wholesale);
        await db.SaveChangesAsync(ct);

        // Reseller -12 %, wholesale -20 % with a quantity break at 10 units.
        foreach (var v in await db.Variants.ToListAsync(ct))
        {
            db.PriceListItems.Add(new PriceListItem { PriceListId = reseller.Id, VariantId = v.Id, PriceHt = Math.Round(v.SalePrice * 0.88m, 2), MinQuantity = 1 });
            db.PriceListItems.Add(new PriceListItem { PriceListId = wholesale.Id, VariantId = v.Id, PriceHt = Math.Round(v.SalePrice * 0.80m, 2), MinQuantity = 1 });
            db.PriceListItems.Add(new PriceListItem { PriceListId = wholesale.Id, VariantId = v.Id, PriceHt = Math.Round(v.SalePrice * 0.75m, 2), MinQuantity = 10 });
        }

        await db.SaveChangesAsync(ct);
    }
}
