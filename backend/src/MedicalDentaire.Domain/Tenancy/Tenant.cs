using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Tenancy;

public enum TenantStatus { Active, Suspended }

/// <summary>A customer organisation. Not tenant-filtered itself. PlanCode is reserved for the SaaS phase.</summary>
public sealed class Tenant : Entity
{
    private Tenant() { }

    public Tenant(string name, string slug)
    {
        Name = name;
        Slug = slug.ToLowerInvariant();
        CreatedAt = DateTime.UtcNow;
    }

    public string Name { get; set; } = "";
    public string Slug { get; private set; } = "";
    public TenantStatus Status { get; set; } = TenantStatus.Active;
    public string? PlanCode { get; set; }
    public DateTime CreatedAt { get; private set; }
}

/// <summary>
/// Host name that serves a tenant's public pages (homepage, sign-in branding): « medical.nocido.com », later the
/// customers' own domains. Not tenant-filtered: it is how an anonymous request finds its tenant.
/// </summary>
public sealed class TenantDomain : Entity
{
    public Guid TenantId { get; set; }
    public string Host { get; set; } = "";
}
