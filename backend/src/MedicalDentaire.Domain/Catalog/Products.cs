using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Catalog;

public enum DeviceClass { I, IIa, IIb, III }

/// <summary>
/// A sellable article. Stock, prices and barcodes hang on its variants (a simple product has one).
/// Lot, expiry and serial tracking are on by default: in medical distribution traceability is the rule
/// and switching it off is an explicit decision for non-medical items.
/// </summary>
public sealed class Product : ReferenceEntity
{
    public string Name { get; set; } = "";
    public string? NameAr { get; set; }
    public string? Description { get; set; }
    public Guid CategoryId { get; set; }
    public Category? Category { get; set; }
    public Guid? BrandId { get; set; }
    public Brand? Brand { get; set; }
    public Guid UnitId { get; set; }
    public UnitOfMeasure? Unit { get; set; }
    public Guid TaxRateId { get; set; }
    public Settings.TaxRate? TaxRate { get; set; }

    public string? Manufacturer { get; set; }
    public string? ManufacturerRef { get; set; }
    public DeviceClass? DeviceClass { get; set; }
    public string? RegistrationNumber { get; set; }

    public bool TrackLots { get; set; } = true;
    public bool TrackExpiry { get; set; } = true;
    public bool TrackSerials { get; set; }
    public bool IsActive { get; set; } = true;
    public Guid? ImageFileId { get; set; }

    /// <summary>Highlighted in « Nos produits » on the public site (photo, name; the price only if the site shows prices).</summary>
    public bool IsFeaturedOnSite { get; set; }

    public List<ProductVariant> Variants { get; } = [];
}

public sealed class ProductVariant : ReferenceEntity
{
    public Guid ProductId { get; set; }
    public Product? Product { get; set; }
    public string Sku { get; set; } = "";

    /// <summary>Variant label, e.g. "Taille M / Bleu". Empty for a simple product.</summary>
    public string? Name { get; set; }

    /// <summary>Attribute values as JSON ({"Taille":"M"}), for display and filters.</summary>
    public string? Attributes { get; set; }

    public decimal PurchasePrice { get; set; }
    public decimal SalePrice { get; set; }

    /// <summary>Weighted average unit cost (CUMP), maintained by the stock engine on every receipt.</summary>
    public decimal AverageCost { get; set; }

    public decimal MinStock { get; set; }
    public decimal MaxStock { get; set; }
    public bool IsActive { get; set; } = true;

    public List<Barcode> Barcodes { get; } = [];

    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? Product?.Name ?? Sku : $"{Product?.Name} — {Name}";
}

public enum BarcodeSymbology { Ean13, Ean8, UpcA, Code128, Gs1 }

public enum BarcodeSource { Supplier, Internal }

/// <summary>A code that identifies a variant when scanned. Unique per tenant.</summary>
public sealed class Barcode : TenantEntity
{
    public Guid VariantId { get; set; }
    public string Code { get; set; } = "";
    public BarcodeSymbology Symbology { get; set; }
    public BarcodeSource Source { get; set; }
    public bool IsPrimary { get; set; }
}

public sealed class PriceList : ReferenceEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public bool IsDefault { get; set; }
    public List<PriceListItem> Items { get; } = [];
}

/// <summary>HT price of a variant in a price list, from a minimum quantity (quantity breaks).</summary>
public sealed class PriceListItem : TenantEntity
{
    public Guid PriceListId { get; set; }
    public Guid VariantId { get; set; }
    public ProductVariant? Variant { get; set; }
    public decimal PriceHt { get; set; }
    public decimal MinQuantity { get; set; } = 1;
}
