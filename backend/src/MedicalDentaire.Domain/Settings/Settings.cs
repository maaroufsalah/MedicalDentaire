using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Settings;

/// <summary>Legal identity of the company, printed on every document (Moroccan identifiers).</summary>
public sealed class CompanyProfile : TenantEntity
{
    public string LegalName { get; set; } = "";
    public string? TradeName { get; set; }
    public string? Ice { get; set; }
    public string? IdentifiantFiscal { get; set; }
    public string? Rc { get; set; }
    public string? Patente { get; set; }
    public string? Cnss { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Website { get; set; }
    public string? BankName { get; set; }
    public string? Rib { get; set; }
    /// <summary>Share capital ("capital social"), a mandatory mention on commercial documents when known.</summary>
    public decimal? ShareCapital { get; set; }
    public string Currency { get; set; } = "MAD";

    /// <summary>Two-digit prefix (20-29) of internally generated EAN-13 codes.</summary>
    public string InternalBarcodePrefix { get; set; } = "21";

    /// <summary>Business sector code (see <c>Sectors</c>): picks the templates that pre-configure the tenant.</summary>
    public string Sector { get; set; } = "generic";

    /// <summary>Main colour of the tenant's identity, « #RRGGBB » (public site, sign-in page). Null: the product default.</summary>
    public string? BrandColor { get; set; }

    /// <summary>Colour palette of the ERP for everyone who has not picked one. Null: the product default palette.</summary>
    public string? DefaultPalette { get; set; }

    /// <summary>False: users cannot pick their own palette, the default palette applies to everyone.</summary>
    public bool AllowUserPalette { get; set; } = true;
}

public sealed class TaxRate : ReferenceEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Rate { get; set; }
    public bool IsDefault { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class PaymentTerm : ReferenceEntity
{
    public string Name { get; set; } = "";
    public int Days { get; set; }
    public bool EndOfMonth { get; set; }

    public DateOnly DueDate(DateOnly from)
    {
        var due = from.AddDays(Days);
        return EndOfMonth ? new DateOnly(due.Year, due.Month, DateTime.DaysInMonth(due.Year, due.Month)) : due;
    }
}

public enum DocumentType
{
    PurchaseOrder,
    GoodsReceipt,
    SupplierInvoice,
    SupplierReturn,
    Quote,
    SalesOrder,
    DeliveryNote,
    Invoice,
    CreditNote,
    PaymentIn,
    PaymentOut,
    StockAdjustment,
    StockTransfer,
    InventoryCount,
    CashSession,
    Customer,
    Supplier,
    InternalBarcode,
    SupplierCreditNote,
    Shipment,
    CodRemittance,
    PosTicket,
}

/// <summary>
/// Numbering counter per document type and year. Incremented under a row lock inside the
/// business transaction, so legal documents (invoices) get gapless numbers.
/// </summary>
public sealed class DocumentSequence : TenantEntity
{
    public DocumentType DocumentType { get; set; }
    public int Year { get; set; }
    public string Prefix { get; set; } = "";
    public long NextNumber { get; set; } = 1;
    public int Padding { get; set; } = 5;

    public string Take()
    {
        var number = NextNumber++;
        var digits = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return DocumentType switch
        {
            DocumentType.InternalBarcode => digits,
            // Partner codes are not yearly: CL00042, FR00007.
            DocumentType.Customer or DocumentType.Supplier => Prefix + digits.PadLeft(Padding, '0'),
            _ => $"{Prefix}-{Year}-{digits.PadLeft(Padding, '0')}",
        };
    }

    public static string DefaultPrefix(DocumentType type) => type switch
    {
        DocumentType.PurchaseOrder => "BC",
        DocumentType.GoodsReceipt => "BR",
        DocumentType.SupplierInvoice => "FF",
        DocumentType.SupplierReturn => "RF",
        DocumentType.Quote => "DV",
        DocumentType.SalesOrder => "CMD",
        DocumentType.DeliveryNote => "BL",
        DocumentType.Invoice => "FA",
        DocumentType.CreditNote => "AV",
        DocumentType.PaymentIn => "ENC",
        DocumentType.PaymentOut => "DEC",
        DocumentType.StockAdjustment => "AJ",
        DocumentType.StockTransfer => "TR",
        DocumentType.InventoryCount => "INV",
        DocumentType.CashSession => "CS",
        DocumentType.Customer => "CL",
        DocumentType.Supplier => "FR",
        DocumentType.InternalBarcode => "",
        DocumentType.SupplierCreditNote => "AVF",
        DocumentType.Shipment => "EXP",
        DocumentType.CodRemittance => "RDF",
        DocumentType.PosTicket => "TK",
        _ => "DOC",
    };
}

/// <summary>What a stored file is for: picks its folder, its allowed formats, its size limit and who may read it.</summary>
public enum FileCategory { Branding, Showcase, ProductImage, Document, Attachment, Import, Export }

/// <summary>
/// One file kept by the platform (logo, product photo, archived PDF, delivery proof, imported workbook…). The bytes
/// live in the file storage under <see cref="StorageKey"/>, a path built by the platform and never from the name sent
/// by the user; this row carries who may read it and the SHA-256 proving it was not altered.
/// </summary>
public sealed class FileObject : TenantEntity, ISoftDeletable
{
    public FileCategory Category { get; set; }

    /// <summary>Owner of the file when known (« Product », « Invoice », « GoodsReceiptLine »…), with <see cref="EntityId"/>.</summary>
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }

    /// <summary>Sub-kind inside the owner: the logo slot (« primary », « dark »…) or the language of an archived PDF.</summary>
    public string? Variant { get; set; }

    public string StorageKey { get; set; } = "";
    public string OriginalName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long Size { get; set; }
    public string Sha256 { get; set; } = "";

    /// <summary>Served without sign-in (branding, public site images). Everything else needs a session of the tenant.</summary>
    public bool IsPublic { get; set; }

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
