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

    /// <summary>« Afficher les prix sur le site »: featured products show their price list price.</summary>
    public bool ShowPrices { get; set; }

    /// <summary>« Afficher les mentions légales sur le site »: ICE, RC and IF in the public footer. Off by default (confidential).</summary>
    public bool ShowLegalMentions { get; set; }
}

/// <summary>One entry of « Nos services » on the public site, managed by the administrator.</summary>
public sealed class ShowcaseService : TenantEntity
{
    public string Title { get; set; } = "";
    public string? TitleAr { get; set; }
    public string? Description { get; set; }
    public string? DescriptionAr { get; set; }
    public string? Icon { get; set; }
    public int SortOrder { get; set; }
    public bool IsVisible { get; set; } = true;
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
