using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain.Catalog;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Catalog;

/// <summary>One spreadsheet row = one variant. Rows with the same product name form one product.</summary>
public sealed record ProductSheetRow(
    int RowNumber, string? ProductName, string? NameAr, string? Sku, string? VariantName, string? Category, string? Brand, string? Unit,
    decimal? VatRate, decimal? PurchasePrice, decimal? SalePrice, string? Barcode, decimal? MinStock, decimal? MaxStock,
    bool? TrackLots, bool? TrackExpiry, bool? TrackSerials, string? Manufacturer, string? ManufacturerRef, string? DeviceClass, string? RegistrationNumber);

public interface IProductSpreadsheet
{
    IReadOnlyList<ProductSheetRow> Read(Stream content);
    byte[] Write(IReadOnlyList<ProductSheetRow> rows);
}

public sealed record ImportError(int Row, string Message);

public sealed record ImportResult(int Created, int Updated, IReadOnlyList<ImportError> Errors);

public sealed record ImportProducts(Stream Content) : ICommand<ImportResult>;

public sealed record ExportProducts : IQuery<byte[]>;

internal sealed class ProductImportHandlers(IAppDbContext db, IProductSpreadsheet sheet, IBarcodeAllocator barcodes, IAuditTrail audit)
    : ICommandHandler<ImportProducts, ImportResult>, IQueryHandler<ExportProducts, byte[]>
{
    public async Task<ImportResult> Handle(ImportProducts c, CancellationToken ct)
    {
        var rows = sheet.Read(c.Content);
        var errors = new List<ImportError>();
        var valid = new List<ProductSheetRow>();
        var seenSkus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var r in rows)
        {
            var problem = r switch
            {
                { ProductName: null or "" } => "Product name is required.",
                { Sku: null or "" } => "SKU is required.",
                { Category: null or "" } => "Category is required.",
                { SalePrice: < 0 } or { PurchasePrice: < 0 } => "Prices cannot be negative.",
                _ when !seenSkus.Add(r.Sku!.Trim()) => $"SKU {r.Sku} appears twice in the file.",
                { Barcode: { Length: 8 or 12 or 13 } code } when code.All(char.IsAsciiDigit) && !Ean.IsValidGtin(code) => $"Barcode {code} has an invalid check digit.",
                { DeviceClass: { Length: > 0 } dc } when !Enum.TryParse<DeviceClass>(dc, true, out _) => $"Unknown device class {dc} (I, IIa, IIb, III).",
                _ => null,
            };
            if (problem is null) valid.Add(r);
            else errors.Add(new ImportError(r.RowNumber, problem));
        }

        var taxRates = await db.TaxRates.ToListAsync(ct);
        var defaultTax = taxRates.FirstOrDefault(t => t.IsDefault) ?? taxRates.FirstOrDefault();
        var categories = await db.Categories.ToDictionaryAsync(x => x.Name.ToUpperInvariant(), ct);
        var brands = await db.Brands.ToDictionaryAsync(x => x.Name.ToUpperInvariant(), ct);
        var units = await db.Units.ToListAsync(ct);
        var skus = valid.Select(r => r.Sku!.Trim().ToUpperInvariant()).ToList();
        var existing = await db.Variants.Include(v => v.Product).Include(v => v.Barcodes).Where(v => skus.Contains(v.Sku)).ToDictionaryAsync(v => v.Sku, ct);
        var codesInFile = valid.Where(r => !string.IsNullOrWhiteSpace(r.Barcode)).Select(r => r.Barcode!.Trim()).ToList();
        var codeOwners = await db.Barcodes.Where(b => codesInFile.Contains(b.Code)).ToDictionaryAsync(b => b.Code, b => b.VariantId, ct);
        int created = 0, updated = 0;
        var productsByName = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);

        foreach (var r in valid)
        {
            var sku = r.Sku!.Trim().ToUpperInvariant();
            existing.TryGetValue(sku, out var variant);
            var code = r.Barcode?.Trim();
            if (!string.IsNullOrEmpty(code) && codeOwners.TryGetValue(code, out var owner) && owner != variant?.Id)
            {
                errors.Add(new ImportError(r.RowNumber, $"Barcode {code} already belongs to another product."));
                continue;
            }

            var product = variant?.Product;
            if (product is null && !productsByName.TryGetValue(r.ProductName!.Trim(), out product))
            {
                product = db.Products.Add(new Product()).Entity;
            }

            productsByName[r.ProductName!.Trim()] = product;
            product.Name = r.ProductName!.Trim();
            product.NameAr = r.NameAr ?? product.NameAr;
            product.Category = Lookup(categories, r.Category!, name => db.Categories.Add(new Category { Name = name }).Entity);
            product.CategoryId = product.Category.Id;
            if (!string.IsNullOrWhiteSpace(r.Brand))
            {
                product.Brand = Lookup(brands, r.Brand, name => db.Brands.Add(new Brand { Name = name }).Entity);
                product.BrandId = product.Brand.Id;
            }

            var unit = units.FirstOrDefault(u => string.Equals(u.Code, r.Unit, StringComparison.OrdinalIgnoreCase) || string.Equals(u.Name, r.Unit, StringComparison.OrdinalIgnoreCase));
            if (unit is null)
            {
                var unitName = string.IsNullOrWhiteSpace(r.Unit) ? "Pièce" : r.Unit.Trim();
                unit = units.FirstOrDefault(u => u.Name == unitName) ?? db.Units.Add(new UnitOfMeasure { Name = unitName, Code = unitName.Length > 20 ? unitName[..20] : unitName }).Entity;
                if (!units.Contains(unit)) units.Add(unit);
            }

            product.UnitId = unit.Id;
            product.TaxRateId = (r.VatRate is { } vat ? taxRates.FirstOrDefault(t => t.Rate == vat) : null)?.Id ?? (product.TaxRateId != Guid.Empty ? product.TaxRateId : defaultTax!.Id);
            product.TrackLots = r.TrackLots ?? product.TrackLots;
            product.TrackExpiry = r.TrackExpiry ?? product.TrackExpiry;
            product.TrackSerials = r.TrackSerials ?? product.TrackSerials;
            product.Manufacturer = r.Manufacturer ?? product.Manufacturer;
            product.ManufacturerRef = r.ManufacturerRef ?? product.ManufacturerRef;
            product.DeviceClass = Enum.TryParse<DeviceClass>(r.DeviceClass, true, out var dc) ? dc : product.DeviceClass;
            product.RegistrationNumber = r.RegistrationNumber ?? product.RegistrationNumber;

            if (variant is null)
            {
                variant = new ProductVariant { Sku = sku };
                product.Variants.Add(variant);
                existing[sku] = variant;
                created++;
            }
            else
            {
                updated++;
            }

            variant.Name = string.IsNullOrWhiteSpace(r.VariantName) ? variant.Name : r.VariantName.Trim();
            variant.PurchasePrice = r.PurchasePrice ?? variant.PurchasePrice;
            variant.SalePrice = r.SalePrice ?? variant.SalePrice;
            variant.MinStock = r.MinStock ?? variant.MinStock;
            variant.MaxStock = r.MaxStock ?? variant.MaxStock;
            if (variant.AverageCost == 0) variant.AverageCost = variant.PurchasePrice;

            if (!string.IsNullOrEmpty(code) && variant.Barcodes.All(b => b.Code != code))
            {
                variant.Barcodes.Add(new Barcode { Code = code, Symbology = Ean.Detect(code), Source = BarcodeSource.Supplier, IsPrimary = variant.Barcodes.Count == 0 });
                codeOwners[code] = variant.Id;
            }
            else if (variant.Barcodes.Count == 0)
            {
                variant.Barcodes.Add(new Barcode { Code = await barcodes.NextInternalAsync(ct), Symbology = BarcodeSymbology.Ean13, Source = BarcodeSource.Internal, IsPrimary = true });
            }
        }

        audit.Record("ProductsImported", nameof(Product), null, new { created, updated, errors = errors.Count });
        await db.SaveChangesAsync(ct);
        return new ImportResult(created, updated, errors.OrderBy(e => e.Row).ToList());
    }

    private static T Lookup<T>(Dictionary<string, T> map, string name, Func<string, T> create)
    {
        var key = name.Trim().ToUpperInvariant();
        if (!map.TryGetValue(key, out var value))
        {
            value = create(name.Trim());
            map[key] = value;
        }

        return value;
    }

    public async Task<byte[]> Handle(ExportProducts q, CancellationToken ct)
    {
        var rows = await db.Variants.AsNoTracking().OrderBy(v => v.Product!.Name).ThenBy(v => v.Sku)
            .Select(v => new ProductSheetRow(0, v.Product!.Name, v.Product.NameAr, v.Sku, v.Name, v.Product.Category!.Name,
                v.Product.Brand != null ? v.Product.Brand.Name : null, v.Product.Unit!.Name, v.Product.TaxRate!.Rate, v.PurchasePrice, v.SalePrice,
                v.Barcodes.Where(b => b.IsPrimary).Select(b => b.Code).FirstOrDefault(), v.MinStock, v.MaxStock,
                v.Product.TrackLots, v.Product.TrackExpiry, v.Product.TrackSerials, v.Product.Manufacturer, v.Product.ManufacturerRef,
                v.Product.DeviceClass != null ? v.Product.DeviceClass.ToString() : null, v.Product.RegistrationNumber))
            .ToListAsync(ct);
        return sheet.Write(rows);
    }
}
