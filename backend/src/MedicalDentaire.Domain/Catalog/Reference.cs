using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Catalog;

public sealed class UnitOfMeasure : ReferenceEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
}

public sealed class Brand : ReferenceEntity
{
    public string Name { get; set; } = "";
}

/// <summary>Product category tree (one level of nesting is enough in practice, deeper is allowed).</summary>
public sealed class Category : ReferenceEntity
{
    public string Name { get; set; } = "";
    public string? NameAr { get; set; }
    public Guid? ParentId { get; set; }
    public Category? Parent { get; set; }

    /// <summary>Shown in « Nos produits » on the public site, with its image and its public description.</summary>
    public bool IsVisibleOnSite { get; set; }
    public string? SiteDescription { get; set; }
    public string? SiteDescriptionAr { get; set; }
    public Guid? ImageFileId { get; set; }
    public int SiteOrder { get; set; }
}
