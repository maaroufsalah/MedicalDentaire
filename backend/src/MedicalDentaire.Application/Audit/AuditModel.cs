using System.Text.Json;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain.Audit;

namespace MedicalDentaire.Application.Audit;

/// <summary>
/// One changed field. <see cref="Type"/> tells the screen how to format the values (money, qty, percent, date, bool,
/// enum:&lt;EnumName&gt;, ref = already a display name, text, number, secret = changed but never shown). Values are
/// invariant strings (dot decimals, ISO dates), never translated: the screen formats them in the reader's language.
/// </summary>
public sealed record AuditFieldChange(string Name, string Type, string? Old, string? New);

/// <summary>
/// One line of a document (or a stock movement it produced): op = added / removed / updated / moved.
/// Quantity is signed for movements (+ entry, − exit, unsigned for a transfer).
/// </summary>
public sealed record AuditLineChange(
    string Op,
    string? Label,
    string? Kind = null,
    string? Quantity = null,
    string? Unit = null,
    string? Lot = null,
    string? Location = null,
    string? ToLocation = null,
    IReadOnlyList<AuditFieldChange>? Fields = null);

/// <summary>Structured content of an audit row (stored as JSON in the Changes column).</summary>
public sealed record AuditPayload(
    IReadOnlyList<AuditFieldChange> Fields,
    IReadOnlyList<AuditLineChange> Lines,
    int LinesTotal = 0,
    IReadOnlyDictionary<string, string?>? Details = null)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string Serialize() => JsonSerializer.Serialize(this, Json);

    /// <summary>Rows written before the structured format carry a flat dictionary: they render without details.</summary>
    public static AuditPayload? TryParse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return null;
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object || !doc.RootElement.TryGetProperty("fields", out _)) return null;
            return doc.RootElement.Deserialize<AuditPayload>(Json);
        }
        catch (JsonException)
        {
            return null;
        }
    }
}

/// <summary>Naming rules of the activity journal, shared by the capture (infrastructure) and the queries.</summary>
public static class AuditRules
{
    public const int MaxLines = 200;
    public const int ExportLimit = 5000;

    private static readonly string[] StatusSuffixes =
    [
        "Validated", "Confirmed", "Cancelled", "Issued", "Closed", "Opened", "Converted", "Posted", "Blocked", "Unblocked", "Delivered",
        "Returned", "StatusChanged", "Received", "Made", "Refunded", "Reopened", "Sent", "Accepted", "Rejected", "Invoiced", "Allocated",
        "Overridden",
    ];

    /// <summary>Kind of an explicit business action, from its name.</summary>
    public static string KindOf(string action)
    {
        if (action is "Created" || action.EndsWith("Created", StringComparison.Ordinal)) return AuditKinds.Create;
        if (action is "Deleted" || action.EndsWith("Deleted", StringComparison.Ordinal) || action.EndsWith("Removed", StringComparison.Ordinal)) return AuditKinds.Delete;
        if (action is "Updated" || action.EndsWith("Updated", StringComparison.Ordinal) || action.EndsWith("Saved", StringComparison.Ordinal) || action.EndsWith("Changed", StringComparison.Ordinal) && action != "ShipmentStatusChanged")
        {
            return AuditKinds.Update;
        }

        return StatusSuffixes.Any(s => action.EndsWith(s, StringComparison.Ordinal)) ? AuditKinds.Status : AuditKinds.Other;
    }

    /// <summary>
    /// Explicit events that only restate a create / update / delete the automatic trail already records for the same
    /// row: merged into that row, which keeps its generic action (no double entry).
    /// </summary>
    public static bool RestatesCrud(string action) =>
        KindOf(action) is AuditKinds.Create or AuditKinds.Update or AuditKinds.Delete;

    /// <summary>Record pages with a history tab: URL segment → entity types shown and the permission needed to read them.</summary>
    public static readonly IReadOnlyList<(string Segment, string[] EntityTypes, string Permission)> HistoryTargets =
    [
        ("products", ["Product"], Permissions.Catalog.View),
        ("customers", ["Customer"], Permissions.Partners.View),
        ("suppliers", ["Supplier"], Permissions.Partners.View),
        ("quotes", ["Quote"], Permissions.Sales.View),
        ("sales-orders", ["SalesOrder"], Permissions.Sales.View),
        ("delivery-notes", ["DeliveryNote"], Permissions.Sales.View),
        ("invoices", ["Invoice", "PosSale"], Permissions.Sales.View),
        ("credit-notes", ["CreditNote"], Permissions.Sales.View),
        ("purchase-orders", ["PurchaseOrder"], Permissions.Purchasing.View),
        ("receipts", ["GoodsReceipt"], Permissions.Purchasing.View),
        ("supplier-invoices", ["SupplierInvoice"], Permissions.Purchasing.View),
        ("supplier-returns", ["SupplierReturn"], Permissions.Purchasing.View),
        ("supplier-credit-notes", ["SupplierCreditNote"], Permissions.Purchasing.View),
        ("payments", ["Payment"], Permissions.Payments.View),
        ("stock-adjustments", ["StockAdjustment"], Permissions.Stock.View),
        ("stock-transfers", ["StockTransfer"], Permissions.Stock.View),
        ("inventories", ["InventoryCount"], Permissions.Stock.View),
        ("cash-sessions", ["CashSession"], Permissions.Cash.View),
        ("shipments", ["Shipment"], Permissions.Deliveries.View),
        ("remittances", ["CodRemittance"], Permissions.Deliveries.View),
    ];

    /// <summary>Functional module of an entity, from the domain namespace it lives in.</summary>
    public static string ModuleOf(Type? clrType) => clrType?.Namespace?.Split('.').LastOrDefault() switch
    {
        "Catalog" => "catalog",
        "Partners" => "partners",
        "Purchasing" => "purchasing",
        "Sales" => "sales",
        "Stock" => "stock",
        "Payments" => "payments",
        "Deliveries" => "deliveries",
        "Accounting" => "accounting",
        "Identity" => "users",
        _ => "settings",
    };

    public static readonly IReadOnlyList<string> Modules = ["catalog", "partners", "purchasing", "sales", "stock", "payments", "deliveries", "accounting", "users", "settings"];
}
