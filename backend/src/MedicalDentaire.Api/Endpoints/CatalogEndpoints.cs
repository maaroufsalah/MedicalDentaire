using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Catalog;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Search;
using MedicalDentaire.Application.Security;

namespace MedicalDentaire.Api.Endpoints;

internal static class CatalogEndpoints
{
    public sealed record PriceListRequest(string Code, string Name, bool IsDefault);
    public sealed record PriceListItemRequest(Guid VariantId, decimal PriceHt, decimal MinQuantity);
    public sealed record LabelsRequest(IReadOnlyList<LabelRequestItem> Items, LabelFormat Format, bool ShowPrice);

    public sealed record ProductSiteRequest(bool IsFeaturedOnSite);

    public static void MapCatalog(this IEndpointRouteBuilder api)
    {
        var products = api.MapGroup("/catalog/products").WithTags("Catalog");
        products.MapGet("/", ([AsParameters] PageRequest page, Guid? categoryId, Guid? brandId, bool? active, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListProducts(page, categoryId, brandId, active), ct)).RequirePermission(Permissions.Catalog.View);
        products.MapGet("/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetProduct(id), ct)).RequirePermission(Permissions.Catalog.View);
        products.MapPost("/", (ProductDto body, IDispatcher d, CancellationToken ct) => d.Send(new SaveProduct(body with { Id = null }), ct)).RequirePermission(Permissions.Catalog.Manage);
        products.MapPut("/{id:guid}", (Guid id, ProductDto body, IDispatcher d, CancellationToken ct) => d.Send(new SaveProduct(body with { Id = id }), ct)).RequirePermission(Permissions.Catalog.Manage);
        products.MapDelete("/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new DeleteProduct(id), ct)).RequirePermission(Permissions.Catalog.Manage);

        products.MapGet("/export", async (IDispatcher d, CancellationToken ct) =>
            Results.File(await d.Query(new ExportProducts(), ct), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"produits-{DateTime.UtcNow:yyyyMMdd}.xlsx"))
            .RequirePermission(Permissions.Catalog.View);
        products.MapPost("/import", async (IFormFile file, IDispatcher d, Application.Files.IFileService files, Infrastructure.Persistence.AppDbContext db, CancellationToken ct) =>
        {
            // The workbook is checked (real XLSX, no macros) and kept under imports/{yyyy-mm}/ for the audit trail, then read.
            var bytes = await FileEndpoints.ReadAsync(file, Application.Files.FileRules.For(Domain.Settings.FileCategory.Import).MaxBytes, ct);
            await files.StoreAsync(new Application.Files.FileUpload(Domain.Settings.FileCategory.Import, bytes, file.FileName, "ProductImport"), ct);
            await db.SaveChangesAsync(ct);
            using var stream = new MemoryStream(bytes, writable: false);
            return Results.Ok(await d.Send(new ImportProducts(stream), ct));
        }).RequirePermission(Permissions.Catalog.Import).DisableAntiforgery();

        // Public site: featured flag and product photo (the photo is also shown at the till).
        products.MapPut("/{id:guid}/site", (Guid id, ProductSiteRequest b, IDispatcher d, CancellationToken ct) =>
            d.Send(new Application.Showcase.SetProductSite(id, b.IsFeaturedOnSite), ct)).RequirePermission(Permissions.Catalog.Manage);
        products.MapPost("/{id:guid}/image", async (Guid id, IFormFile file, IDispatcher d, CancellationToken ct) =>
            await d.Send(new Application.Showcase.SetProductImage(id, await FileEndpoints.ReadAsync(file, 4 * 1024 * 1024, ct), file.FileName), ct))
            .RequirePermission(Permissions.Catalog.Manage).DisableAntiforgery();
        products.MapDelete("/{id:guid}/image", (Guid id, IDispatcher d, CancellationToken ct) =>
            d.Send(new Application.Showcase.SetProductImage(id, null, null), ct)).RequirePermission(Permissions.Catalog.Manage);

        api.MapGet("/catalog/variants", ([AsParameters] PageRequest page, bool? activeOnly, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListVariants(page, activeOnly ?? true), ct)).WithTags("Catalog").RequirePermission(Permissions.Catalog.View);
        api.MapGet("/catalog/lookup/{code}", async (string code, IDispatcher d, CancellationToken ct) =>
            await d.Query(new LookupCode(code), ct) is { } hit ? Results.Ok(hit) : Results.Problem(statusCode: 404, title: "Not Found", detail: "Unknown code.",
                extensions: new Dictionary<string, object?> { ["code"] = "UNKNOWN_CODE" }))
            .WithTags("Catalog").RequirePermission(Permissions.Catalog.View);

        api.MapPost("/catalog/labels", async (LabelsRequest b, bool? zpl, IDispatcher d, CancellationToken ct) =>
        {
            var file = await d.Query(new GenerateLabels(b.Items, b.Format, b.ShowPrice, zpl == true), ct);
            return Results.File(file.Content, file.ContentType, file.FileName);
        }).WithTags("Catalog").RequirePermission(Permissions.Catalog.PrintLabels);

        var lists = api.MapGroup("/catalog/price-lists").WithTags("Catalog");
        lists.MapGet("/", (IDispatcher d, CancellationToken ct) => d.Query(new ListPriceLists(), ct)).RequirePermission(Permissions.Catalog.View);
        lists.MapPost("/", (PriceListRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SavePriceList(null, b.Code, b.Name, b.IsDefault), ct)).RequirePermission(Permissions.Catalog.ManagePrices);
        lists.MapPut("/{id:guid}", (Guid id, PriceListRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SavePriceList(id, b.Code, b.Name, b.IsDefault), ct)).RequirePermission(Permissions.Catalog.ManagePrices);
        lists.MapDelete("/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new DeletePriceList(id), ct)).RequirePermission(Permissions.Catalog.ManagePrices);
        lists.MapGet("/{id:guid}/items", (Guid id, [AsParameters] PageRequest page, IDispatcher d, CancellationToken ct) => d.Query(new ListPriceListItems(id, page), ct)).RequirePermission(Permissions.Catalog.View);
        lists.MapPost("/{id:guid}/items", (Guid id, PriceListItemRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SavePriceListItem(id, null, b.VariantId, b.PriceHt, b.MinQuantity), ct)).RequirePermission(Permissions.Catalog.ManagePrices);
        lists.MapPut("/{id:guid}/items/{itemId:guid}", (Guid id, Guid itemId, PriceListItemRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SavePriceListItem(id, itemId, b.VariantId, b.PriceHt, b.MinQuantity), ct)).RequirePermission(Permissions.Catalog.ManagePrices);
        lists.MapDelete("/{id:guid}/items/{itemId:guid}", (Guid id, Guid itemId, IDispatcher d, CancellationToken ct) => d.Send(new DeletePriceListItem(id, itemId), ct)).RequirePermission(Permissions.Catalog.ManagePrices);

        api.MapGet("/search", (string q, IDispatcher d, CancellationToken ct) => d.Query(new GlobalSearch(q), ct)).WithTags("Search").RequireAuthorization()
            .WithMetadata(new PermissionMetadata("Authenticated"));
    }
}
