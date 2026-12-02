using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Audit;

/// <summary>Append-only trail of changes and sensitive actions.</summary>
public sealed class AuditLog : Entity, ITenantOwned
{
    public Guid TenantId { get; set; }
    public Guid? UserId { get; set; }
    public string Action { get; set; } = "";
    public string EntityType { get; set; } = "";
    public string? EntityId { get; set; }
    public string? Changes { get; set; }
    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
    public DateTime At { get; set; }
}
