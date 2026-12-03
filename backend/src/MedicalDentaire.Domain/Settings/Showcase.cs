using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Settings;

/// <summary>
/// Public homepage of a tenant (« site vitrine »). One row per tenant, created on the first save; until then the
/// site shows its sector template. The content is a JSON document (sections, FR/AR texts, lists, contact, SEO) whose
/// shape is owned by the application layer, so new sections need no migration.
/// </summary>
public sealed class ShowcaseSite : TenantEntity
{
    public bool IsPublished { get; set; } = true;
    public string Content { get; set; } = "{}";
    public uint Version { get; set; }
}

public enum ContactRequestStatus { New, InProgress, Done, Spam }

/// <summary>A message left through the public homepage contact form, followed up by the sales team.</summary>
public sealed class ContactRequest : TenantEntity
{
    public string Name { get; set; } = "";
    public string? Organization { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string Message { get; set; } = "";
    public string Locale { get; set; } = "fr";
    public ContactRequestStatus Status { get; set; } = ContactRequestStatus.New;
    public string? Notes { get; set; }
}
