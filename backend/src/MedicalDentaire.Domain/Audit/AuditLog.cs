using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Audit;

/// <summary>
/// Append-only trail of changes and business actions (the database refuses UPDATE and DELETE). Each row carries
/// everything needed to render it later as a sentence, even if the user, role or document it names has changed since:
/// actor name and role at the time, document number or record name, per-field old → new values and line summaries.
/// </summary>
public sealed class AuditLog : Entity, ITenantOwned
{
    public Guid TenantId { get; set; }
    public Guid? UserId { get; set; }

    /// <summary>Actor's full name when the action happened (snapshot).</summary>
    public string? UserName { get; set; }

    /// <summary>Actor's role(s) when the action happened (snapshot, comma separated role names).</summary>
    public string? UserRole { get; set; }

    /// <summary>Business action: Created / Updated / Deleted / StatusChanged, or an explicit event (GoodsReceiptValidated…).</summary>
    public string Action { get; set; } = "";

    /// <summary>Kind of action, for filtering: see <see cref="AuditKinds"/>.</summary>
    public string Kind { get; set; } = AuditKinds.Other;

    /// <summary>Functional module (catalog, sales, stock…), for filtering.</summary>
    public string Module { get; set; } = "";

    public string EntityType { get; set; } = "";
    public string? EntityId { get; set; }

    /// <summary>Document number or record name at the time (« BR-2026-00008 », « Gants nitrile M »).</summary>
    public string? EntityLabel { get; set; }

    /// <summary>Record the entity belongs to (a variant belongs to its product), so its history shows there too.</summary>
    public string? ParentType { get; set; }
    public string? ParentId { get; set; }
    public string? ParentLabel { get; set; }

    /// <summary>Structured payload (fields old → new, line summaries, details), JSON.</summary>
    public string? Changes { get; set; }

    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
    public DateTime At { get; set; }
}

/// <summary>Action kinds shown as the « type d'action » filter.</summary>
public static class AuditKinds
{
    public const string Create = "create";
    public const string Update = "update";
    public const string Delete = "delete";
    public const string Status = "status";
    public const string Other = "other";
}
