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

        // Only files flagged public (logo, favicon, site images); ids are random Guid v7, the content never changes for an id.
        pub.MapGet("/files/{id:guid}", async (Guid id, AppDbContext db, IFileStorage storage, HttpContext http, CancellationToken ct) =>
        {
            var file = await db.StoredFiles.IgnoreQueryFilters([AppDbContext.TenantFilter]).AsNoTracking().FirstOrDefaultAsync(f => f.Id == id && f.IsPublic, ct);
            var stream = file is null ? null : await storage.OpenAsync(file.Key, ct);
            if (stream is null) return Results.NotFound();
            http.Response.Headers.CacheControl = "public, max-age=31536000, immutable";
            return Results.File(stream, file!.ContentType);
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
        {
            // One byte past the limit at most: enough for the validator to refuse an oversized file without buffering it whole.
            await using var input = file.OpenReadStream();
            var buffer = new byte[Math.Min(file.Length, UploadShowcaseImageValidatorLimit + 1)];
            await input.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, ct);
            return await d.Send(new UploadShowcaseImage(buffer, file.ContentType ?? "", file.FileName), ct);
        }).DisableAntiforgery().RequirePermission(Permissions.Showcase.Manage);

        var requests = api.MapGroup("/contact-requests").WithTags("Contact requests");
        requests.MapGet("/", ([AsParameters] PageRequest page, ContactRequestStatus? status, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListContactRequests(page, status), ct)).RequirePermission(Permissions.ContactRequests.View);
        requests.MapPut("/{id:guid}", (Guid id, ContactRequestUpdate body, IDispatcher d, CancellationToken ct) =>
            d.Send(new UpdateContactRequest(id, body.Status, body.Notes), ct)).RequirePermission(Permissions.ContactRequests.Manage);
    }

    private const int UploadShowcaseImageValidatorLimit = 4 * 1024 * 1024;
}
