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
    /// <summary>Logo printed at the top of documents: a stored PNG/JPEG file (≤ 500 KB), set through its own upload endpoint.</summary>
    public Guid? LogoFileId { get; set; }

    /// <summary>Share capital ("capital social"), a mandatory mention on commercial documents when known.</summary>
    public decimal? ShareCapital { get; set; }
    public string Currency { get; set; } = "MAD";

    /// <summary>Two-digit prefix (20-29) of internally generated EAN-13 codes.</summary>
    public string InternalBarcodePrefix { get; set; } = "21";

    /// <summary>Business sector code (see <c>Sectors</c>): picks the templates that pre-configure the tenant.</summary>
    public string Sector { get; set; } = "generic";

    /// <summary>Main colour of the tenant's identity, « #RRGGBB » (public site, sign-in page). Null: the product default.</summary>
    public string? BrandColor { get; set; }

    /// <summary>Browser tab icon (PNG, square), public like the logo.</summary>
    public Guid? FaviconFileId { get; set; }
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

public sealed class StoredFile : TenantEntity
{
    public string Key { get; set; } = "";
    public string FileName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long Size { get; set; }

    /// <summary>Served without sign-in (logo, favicon, public site images). Everything else needs a session.</summary>
    public bool IsPublic { get; set; }
}
