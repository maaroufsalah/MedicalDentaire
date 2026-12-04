using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Files;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Showcase;

// ---------- What the public site shows from the real catalogue ----------

/// <summary>A catalogue category marked « Visible sur le site ».</summary>
public sealed record PublicCategory(Guid Id, string Name, string? NameAr, string? Description, string? DescriptionAr, Guid? ImageId);

/// <summary>A product marked « Mis en avant sur le site ». Prices are null unless the site shows prices.</summary>
public sealed record PublicProduct(Guid Id, string Name, string? NameAr, Guid? ImageId, string? CategoryName, decimal? PriceHt, decimal? PriceTtc);

public sealed record PublicService(Guid Id, string Title, string? TitleAr, string? Description, string? DescriptionAr, string? Icon);

public sealed record ShowcaseServiceDto(Guid? Id, string Title, string? TitleAr, string? Description, string? DescriptionAr, string? Icon, int SortOrder, bool IsVisible);

/// <summary>« Nos produits » block of the public page: categories and featured products, straight from the catalogue.</summary>
public sealed record PublicCatalog(IReadOnlyList<PublicCategory> Categories, IReadOnlyList<PublicProduct> Featured, bool ShowPrices);

internal static class ShowcaseCatalogQueries
{
    public const int MaxFeatured = 12;

    public static async Task<PublicCatalog> CatalogAsync(IAppDbContext db, bool showPrices, CancellationToken ct)
    {
        var categories = await db.Categories.AsNoTracking().Where(c => c.IsVisibleOnSite)
            .OrderBy(c => c.SiteOrder).ThenBy(c => c.Name)
            .Select(c => new PublicCategory(c.Id, c.Name, c.NameAr, c.SiteDescription, c.SiteDescriptionAr, c.ImageFileId))
            .Take(ShowcaseRules.MaxCards).ToListAsync(ct);
        var rows = await db.Products.AsNoTracking().Where(p => p.IsFeaturedOnSite && p.IsActive)
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id, p.Name, p.NameAr, p.ImageFileId, Category = p.Category!.Name,
                Price = p.Variants.Where(v => v.IsActive).Min(v => (decimal?)v.SalePrice), Rate = p.TaxRate!.Rate,
            })
            .Take(MaxFeatured).ToListAsync(ct);
        var featured = rows.Select(p => new PublicProduct(p.Id, p.Name, p.NameAr, p.ImageFileId, p.Category,
            showPrices ? p.Price : null,
            showPrices && p.Price is { } ht ? Math.Round(ht * (1 + p.Rate / 100m), 2, MidpointRounding.AwayFromZero) : null)).ToList();
        return new PublicCatalog(categories, featured, showPrices);
    }

    /// <summary>
    /// The services the tenant manages. A tenant that never created one gets its sector template's list (still served
    /// by the API, never typed in the frontend); the first save replaces it.
    /// </summary>
    public static async Task<(IReadOnlyList<ShowcaseServiceDto> Items, bool FromTemplate)> ServicesAsync(IAppDbContext db, string? sector, CancellationToken ct)
    {
        var rows = await db.ShowcaseServices.AsNoTracking().OrderBy(s => s.SortOrder).ThenBy(s => s.Title)
            .Select(s => new ShowcaseServiceDto(s.Id, s.Title, s.TitleAr, s.Description, s.DescriptionAr, s.Icon, s.SortOrder, s.IsVisible))
            .ToListAsync(ct);
        if (rows.Count > 0) return (rows, false);
        var template = ShowcaseTemplates.For(sector).ServiceItems;
        return (template.Select((s, i) => new ShowcaseServiceDto(null, s.Title.Fr, NullIfEmpty(s.Title.Ar), NullIfEmpty(s.Text.Fr), NullIfEmpty(s.Text.Ar), s.Icon, (i + 1) * 10, true)).ToList(), true);
    }

    public static IReadOnlyList<PublicService> Visible(IEnumerable<ShowcaseServiceDto> items) =>
        items.Where(s => s.IsVisible).Select(s => new PublicService(s.Id ?? Guid.Empty, s.Title, s.TitleAr, s.Description, s.DescriptionAr, s.Icon)).ToList();

    private static string? NullIfEmpty(string? v) => string.IsNullOrWhiteSpace(v) ? null : v;
}

// ---------- « Nos services » administration ----------

public sealed record ListShowcaseServices : IQuery<IReadOnlyList<ShowcaseServiceDto>>;

public sealed record SaveShowcaseService(Guid? Id, string Title, string? TitleAr, string? Description, string? DescriptionAr, string? Icon, int SortOrder, bool IsVisible)
    : ICommand<ShowcaseServiceDto>;

public sealed record DeleteShowcaseService(Guid Id) : ICommand<Unit>;

/// <summary>Turns the sector template list into the tenant's own rows (no-op when it already has rows), in the same order.</summary>
public sealed record AdoptTemplateServices : ICommand<IReadOnlyList<ShowcaseServiceDto>>;

internal sealed class SaveShowcaseServiceValidator : AbstractValidator<SaveShowcaseService>
{
    public SaveShowcaseServiceValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(ShowcaseRules.TitleMax);
        RuleFor(x => x.TitleAr).MaximumLength(ShowcaseRules.TitleMax);
        RuleFor(x => x.Description).MaximumLength(ShowcaseRules.TextMax);
        RuleFor(x => x.DescriptionAr).MaximumLength(ShowcaseRules.TextMax);
        RuleFor(x => x.Icon).Must(i => string.IsNullOrEmpty(i) || ShowcaseRules.Icons.Contains(i)).WithErrorCode("SHOWCASE_ICON_UNKNOWN");
        RuleFor(x => x.SortOrder).InclusiveBetween(0, 10_000);
    }
}

internal sealed class ShowcaseServiceHandlers(IAppDbContext db, IAuditTrail audit)
    : IQueryHandler<ListShowcaseServices, IReadOnlyList<ShowcaseServiceDto>>, ICommandHandler<SaveShowcaseService, ShowcaseServiceDto>,
        ICommandHandler<DeleteShowcaseService, Unit>, ICommandHandler<AdoptTemplateServices, IReadOnlyList<ShowcaseServiceDto>>
{
    public async Task<IReadOnlyList<ShowcaseServiceDto>> Handle(AdoptTemplateServices c, CancellationToken ct)
    {
        if (!await db.ShowcaseServices.AnyAsync(ct))
        {
            await AdoptAsync(ct);
            audit.Record("ShowcaseServicesAdopted", nameof(ShowcaseService), null);
            await db.SaveChangesAsync(ct);
        }

        return await Handle(new ListShowcaseServices(), ct);
    }

    private async Task AdoptAsync(CancellationToken ct)
    {
        var sector = await db.CompanyProfiles.AsNoTracking().Select(p => p.Sector).FirstOrDefaultAsync(ct);
        foreach (var t in (await ShowcaseCatalogQueries.ServicesAsync(db, sector, ct)).Items)
        {
            db.ShowcaseServices.Add(new ShowcaseService
            {
                Title = t.Title, TitleAr = t.TitleAr, Description = t.Description, DescriptionAr = t.DescriptionAr, Icon = t.Icon, SortOrder = t.SortOrder, IsVisible = t.IsVisible,
            });
        }
    }

    public async Task<IReadOnlyList<ShowcaseServiceDto>> Handle(ListShowcaseServices query, CancellationToken ct)
    {
        var sector = await db.CompanyProfiles.AsNoTracking().Select(c => c.Sector).FirstOrDefaultAsync(ct);
        return (await ShowcaseCatalogQueries.ServicesAsync(db, sector, ct)).Items;
    }

    public async Task<ShowcaseServiceDto> Handle(SaveShowcaseService c, CancellationToken ct)
    {
        // First own service: the template list shown so far becomes real rows too, so nothing disappears from the site.
        if (c.Id is null && !await db.ShowcaseServices.AnyAsync(ct)) await AdoptAsync(ct);

        var e = c.Id is { } id
            ? await db.ShowcaseServices.FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw new NotFoundException("ShowcaseService", id)
            : db.ShowcaseServices.Add(new ShowcaseService()).Entity;
        e.Title = c.Title.Trim();
        e.TitleAr = Clean(c.TitleAr);
        e.Description = Clean(c.Description);
        e.DescriptionAr = Clean(c.DescriptionAr);
        e.Icon = Clean(c.Icon);
        e.SortOrder = c.SortOrder;
        e.IsVisible = c.IsVisible;
        audit.Record(c.Id is null ? "ShowcaseServiceCreated" : "ShowcaseServiceUpdated", nameof(ShowcaseService), e.Id, new { e.Title, e.IsVisible });
        await db.SaveChangesAsync(ct);
        return new ShowcaseServiceDto(e.Id, e.Title, e.TitleAr, e.Description, e.DescriptionAr, e.Icon, e.SortOrder, e.IsVisible);
    }

    public async Task<Unit> Handle(DeleteShowcaseService c, CancellationToken ct)
    {
        var e = await db.ShowcaseServices.FirstOrDefaultAsync(s => s.Id == c.Id, ct) ?? throw new NotFoundException("ShowcaseService", c.Id);
        db.ShowcaseServices.Remove(e);
        audit.Record("ShowcaseServiceDeleted", nameof(ShowcaseService), e.Id, new { e.Title });
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }

    private static string? Clean(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();
}

// ---------- Catalogue → site: categories and featured products ----------

public sealed record CategorySiteDto(Guid Id, string Name, string? NameAr, bool IsVisibleOnSite, string? SiteDescription, string? SiteDescriptionAr, Guid? ImageFileId, int SiteOrder);

public sealed record ListCategorySite : IQuery<IReadOnlyList<CategorySiteDto>>;

public sealed record UpdateCategorySite(Guid Id, bool IsVisibleOnSite, string? SiteDescription, string? SiteDescriptionAr, int SiteOrder) : ICommand<CategorySiteDto>;

public sealed record SetCategoryImage(Guid Id, byte[]? Content, string? FileName) : ICommand<CategorySiteDto>;

public sealed record SetProductSite(Guid Id, bool IsFeaturedOnSite) : ICommand<Unit>;

public sealed record SetProductImage(Guid Id, byte[]? Content, string? FileName) : ICommand<ProductImageDto>;

public sealed record ProductImageDto(Guid ProductId, Guid? ImageFileId);

internal sealed class UpdateCategorySiteValidator : AbstractValidator<UpdateCategorySite>
{
    public UpdateCategorySiteValidator()
    {
        RuleFor(x => x.SiteDescription).MaximumLength(ShowcaseRules.TextMax);
        RuleFor(x => x.SiteDescriptionAr).MaximumLength(ShowcaseRules.TextMax);
        RuleFor(x => x.SiteOrder).InclusiveBetween(0, 10_000);
    }
}

internal sealed class CatalogSiteHandlers(IAppDbContext db, IFileService files, IAuditTrail audit)
    : IQueryHandler<ListCategorySite, IReadOnlyList<CategorySiteDto>>, ICommandHandler<UpdateCategorySite, CategorySiteDto>,
        ICommandHandler<SetCategoryImage, CategorySiteDto>, ICommandHandler<SetProductSite, Unit>, ICommandHandler<SetProductImage, ProductImageDto>
{
    public async Task<IReadOnlyList<CategorySiteDto>> Handle(ListCategorySite query, CancellationToken ct) =>
        await db.Categories.AsNoTracking().OrderBy(c => c.SiteOrder).ThenBy(c => c.Name)
            .Select(c => new CategorySiteDto(c.Id, c.Name, c.NameAr, c.IsVisibleOnSite, c.SiteDescription, c.SiteDescriptionAr, c.ImageFileId, c.SiteOrder))
            .ToListAsync(ct);

    public async Task<CategorySiteDto> Handle(UpdateCategorySite c, CancellationToken ct)
    {
        var e = await db.Categories.FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("Category", c.Id);
        e.IsVisibleOnSite = c.IsVisibleOnSite;
        e.SiteDescription = string.IsNullOrWhiteSpace(c.SiteDescription) ? null : c.SiteDescription.Trim();
        e.SiteDescriptionAr = string.IsNullOrWhiteSpace(c.SiteDescriptionAr) ? null : c.SiteDescriptionAr.Trim();
        e.SiteOrder = c.SiteOrder;
        await db.SaveChangesAsync(ct);
        return Dto(e);
    }

    public async Task<CategorySiteDto> Handle(SetCategoryImage c, CancellationToken ct)
    {
        var e = await db.Categories.FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("Category", c.Id);
        // Public image (shown on the site), kept with the other site images.
        e.ImageFileId = c.Content is null ? null : (await files.StoreAsync(new FileUpload(FileCategory.Showcase, c.Content, c.FileName, "Category", e.Id), ct)).Id;
        audit.Record(c.Content is null ? "CategoryImageRemoved" : "CategoryImageChanged", "Category", e.Id);
        await db.SaveChangesAsync(ct);
        return Dto(e);
    }

    public async Task<Unit> Handle(SetProductSite c, CancellationToken ct)
    {
        var e = await db.Products.FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("Product", c.Id);
        if (c.IsFeaturedOnSite && !e.IsFeaturedOnSite && await db.Products.CountAsync(p => p.IsFeaturedOnSite, ct) >= ShowcaseCatalogQueries.MaxFeatured)
        {
            throw new DomainException("SHOWCASE_TOO_MANY_FEATURED", $"At most {ShowcaseCatalogQueries.MaxFeatured} products can be featured.",
                new Dictionary<string, object?> { ["max"] = ShowcaseCatalogQueries.MaxFeatured });
        }

        e.IsFeaturedOnSite = c.IsFeaturedOnSite;
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }

    public async Task<ProductImageDto> Handle(SetProductImage c, CancellationToken ct)
    {
        var e = await db.Products.FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("Product", c.Id);
        e.ImageFileId = c.Content is null ? null : (await files.StoreAsync(new FileUpload(FileCategory.ProductImage, c.Content, c.FileName, "Product", e.Id), ct)).Id;
        audit.Record(c.Content is null ? "ProductImageRemoved" : "ProductImageChanged", "Product", e.Id);
        await db.SaveChangesAsync(ct);
        return new ProductImageDto(e.Id, e.ImageFileId);
    }

    private static CategorySiteDto Dto(Domain.Catalog.Category c) =>
        new(c.Id, c.Name, c.NameAr, c.IsVisibleOnSite, c.SiteDescription, c.SiteDescriptionAr, c.ImageFileId, c.SiteOrder);
}
