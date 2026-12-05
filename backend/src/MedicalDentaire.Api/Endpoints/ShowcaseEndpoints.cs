using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Api.Hosting;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Application.Showcase;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Api.Endpoints;

/// <summary>
/// Public homepage (« site vitrine »): anonymous read of the tenant found from the host name, its public images and
/// the contact form; the administration screen; the contact requests followed by the sales team.
/// </summary>
internal static class ShowcaseEndpoints
{
    /// <summary>Hidden « website » field: people never see it, form-filling robots do.</summary>
    public sealed record ContactForm(string? Host, string? Name, string? Organization, string? Phone, string? Email, string? Message, string? Locale, string? Website);

    public sealed record ContactRequestUpdate(ContactRequestStatus Status, string? Notes);
    public sealed record ServiceRequest(string Title, string? TitleAr, string? Description, string? DescriptionAr, string? Icon, int SortOrder, bool IsVisible);
    public sealed record CategorySiteRequest(bool IsVisibleOnSite, string? SiteDescription, string? SiteDescriptionAr, int SiteOrder);

    public static void MapShowcase(this IEndpointRouteBuilder api)
    {
        var pub = api.MapGroup("/public").WithTags("Public site");

        // The host comes from the query: the Next.js server renders the page and forwards the visitor's host name.
        pub.MapGet("/site", async (string? host, HttpContext http, PublicTenantResolver resolver, ITenantContext tenant, IDispatcher d, CancellationToken ct) =>
        {
            var tenantId = await resolver.ResolveAsync(host ?? http.Request.Host.Host, ct);
            if (tenantId is null) return Results.NotFound();
            using var _ = tenant.Enter(tenantId.Value);
            return Results.Ok(await d.Query(new GetPublicSite(), ct));
        }).AllowAnonymous().RequireRateLimiting(Setup.PublicReadRateLimit);

        // Only files flagged public (branding, site and product images); ids are random Guid v7, the content never changes for an id.
        pub.MapGet("/files/{id:guid}", async (Guid id, AppDbContext db, ITenantDirectory directory, ITenantContext tenant, Application.Files.IFileService files,
            HttpContext http, CancellationToken ct) =>
        {
            // Tenant of a public file through the directory (row-level security), then the row inside that tenant.
            if (await directory.TenantOfPublicFileAsync(id, ct) is not { } tenantId) return Results.NotFound();
            using var _ = tenant.Enter(tenantId);
            var file = await db.Files.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id && f.IsPublic, ct);
            return file is null ? Results.NotFound() : await FileEndpoints.ServeAsync(file, files, http, isPublic: true, ct);
        }).AllowAnonymous().RequireRateLimiting(Setup.PublicReadRateLimit);

        pub.MapPost("/contact", async (ContactForm form, HttpContext http, PublicTenantResolver resolver, ITenantContext tenant, IDispatcher d, CancellationToken ct) =>
        {
            // A filled honeypot gets the same answer as a real message, so the robot learns nothing; nothing is stored.
            if (!string.IsNullOrEmpty(form.Website)) return Results.Accepted();
            var tenantId = await resolver.ResolveAsync(form.Host ?? http.Request.Host.Host, ct);
            if (tenantId is null) return Results.NotFound();
            using var _ = tenant.Enter(tenantId.Value);
            await d.Send(new SubmitContactRequest(form.Name ?? "", form.Organization, form.Phone, form.Email, form.Message ?? "", form.Locale ?? "fr"), ct);
            return Results.Accepted();
        }).AllowAnonymous().RequireRateLimiting(Setup.ContactRateLimit);

        var settings = api.MapGroup("/settings/showcase").WithTags("Settings");
        settings.MapGet("/", (IDispatcher d, CancellationToken ct) => d.Query(new GetShowcaseSettings(), ct)).RequirePermission(Permissions.Showcase.Manage);
        settings.MapPut("/", (SaveShowcase body, IDispatcher d, CancellationToken ct) => d.Send(body, ct)).RequirePermission(Permissions.Showcase.Manage);
        settings.MapPost("/reset", (IDispatcher d, CancellationToken ct) => d.Send(new ResetShowcaseToTemplate(), ct)).RequirePermission(Permissions.Showcase.Manage);
        settings.MapPost("/images", async (IFormFile file, IDispatcher d, CancellationToken ct) =>
            await d.Send(new UploadShowcaseImage(await FileEndpoints.ReadAsync(file, UploadLimit, ct), file.ContentType ?? "", file.FileName), ct))
            .DisableAntiforgery().RequirePermission(Permissions.Showcase.Manage);

        // « Nos services »: managed list, served to the public page by /public/site.
        settings.MapGet("/services", (IDispatcher d, CancellationToken ct) => d.Query(new ListShowcaseServices(), ct)).RequirePermission(Permissions.Showcase.Manage);
        settings.MapPost("/services", (ServiceRequest b, IDispatcher d, CancellationToken ct) =>
            d.Send(new SaveShowcaseService(null, b.Title, b.TitleAr, b.Description, b.DescriptionAr, b.Icon, b.SortOrder, b.IsVisible), ct)).RequirePermission(Permissions.Showcase.Manage);
        settings.MapPut("/services/{id:guid}", (Guid id, ServiceRequest b, IDispatcher d, CancellationToken ct) =>
            d.Send(new SaveShowcaseService(id, b.Title, b.TitleAr, b.Description, b.DescriptionAr, b.Icon, b.SortOrder, b.IsVisible), ct)).RequirePermission(Permissions.Showcase.Manage);
        settings.MapPost("/services/adopt", (IDispatcher d, CancellationToken ct) => d.Send(new AdoptTemplateServices(), ct)).RequirePermission(Permissions.Showcase.Manage);
        settings.MapDelete("/services/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new DeleteShowcaseService(id), ct)).RequirePermission(Permissions.Showcase.Manage);

        // « Nos produits »: catalogue categories shown on the site (flag, public description, image).
        settings.MapGet("/categories", (IDispatcher d, CancellationToken ct) => d.Query(new ListCategorySite(), ct)).RequirePermission(Permissions.Showcase.Manage);
        settings.MapPut("/categories/{id:guid}", (Guid id, CategorySiteRequest b, IDispatcher d, CancellationToken ct) =>
            d.Send(new UpdateCategorySite(id, b.IsVisibleOnSite, b.SiteDescription, b.SiteDescriptionAr, b.SiteOrder), ct)).RequirePermission(Permissions.Showcase.Manage);
        settings.MapPost("/categories/{id:guid}/image", async (Guid id, IFormFile file, IDispatcher d, CancellationToken ct) =>
            await d.Send(new SetCategoryImage(id, await FileEndpoints.ReadAsync(file, UploadLimit, ct), file.FileName), ct))
            .DisableAntiforgery().RequirePermission(Permissions.Showcase.Manage);
        settings.MapDelete("/categories/{id:guid}/image", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new SetCategoryImage(id, null, null), ct))
            .RequirePermission(Permissions.Showcase.Manage);

        var requests = api.MapGroup("/contact-requests").WithTags("Contact requests");
        requests.MapGet("/", ([AsParameters] PageRequest page, ContactRequestStatus? status, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListContactRequests(page, status), ct)).RequirePermission(Permissions.ContactRequests.View);
        requests.MapPut("/{id:guid}", (Guid id, ContactRequestUpdate body, IDispatcher d, CancellationToken ct) =>
            d.Send(new UpdateContactRequest(id, body.Status, body.Notes), ct)).RequirePermission(Permissions.ContactRequests.Manage);
    }

    private const int UploadLimit = 4 * 1024 * 1024;
}
