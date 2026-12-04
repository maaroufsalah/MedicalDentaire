using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Files;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Infrastructure.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Api.Endpoints;

/// <summary>
/// Private files (receipt photos, delivery proofs, attachments…): upload, download within the tenant and short-lived
/// signed links. Public files (branding, site images) are served by <c>/public/files</c>; archived documents by the
/// document endpoints, which check the document permission.
/// </summary>
internal static class FileEndpoints
{
    public static readonly TimeSpan SignedLinkLifetime = TimeSpan.FromMinutes(5);
    private const string LinkPurpose = "MedicalDentaire.Files.SignedLink";

    public sealed record SignedLink(string Url, DateTime ExpiresAt);

    public static void MapFiles(this IEndpointRouteBuilder api)
    {
        // Generic upload: attachments only; the other categories have their own endpoint and permission.
        api.MapPost("/files", async (IFormFile file, string? entityType, Guid? entityId, IFileService files, AppDbContext db, CancellationToken ct) =>
        {
            var bytes = await ReadAsync(file, FileRules.For(FileCategory.Attachment).MaxBytes, ct);
            var stored = await files.StoreAsync(new FileUpload(FileCategory.Attachment, bytes, file.FileName, entityType, entityId), ct);
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { stored.Id, FileName = stored.OriginalName });
        }).WithTags("Files").RequireAuthorization().DisableAntiforgery().WithMetadata(new Authorization.PermissionMetadata("Authenticated"));

        api.MapGet("/files/{id:guid}", async (Guid id, AppDbContext db, IFileService files, ICurrentUser user, HttpContext http, CancellationToken ct) =>
        {
            // Tenant query filter: a file of another tenant is simply not found.
            var file = await db.Files.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct);
            if (file is null || !CanRead(file, user)) return Results.NotFound();
            return await ServeAsync(file, files, http, isPublic: false, ct);
        }).WithTags("Files").RequireAuthorization().WithMetadata(new Authorization.PermissionMetadata("Authenticated"));

        api.MapGet("/files/{id:guid}/link", async (Guid id, AppDbContext db, ICurrentUser user, IDataProtectionProvider protection, TimeProvider clock, CancellationToken ct) =>
        {
            var file = await db.Files.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct);
            if (file is null || !CanRead(file, user)) return Results.NotFound();
            var protector = protection.CreateProtector(LinkPurpose).ToTimeLimitedDataProtector();
            var expires = clock.GetUtcNow().Add(SignedLinkLifetime);
            var token = protector.Protect($"{file.TenantId:N}:{file.Id:N}", expires);
            return Results.Ok(new SignedLink($"/api/files/signed/{Uri.EscapeDataString(token)}", expires.UtcDateTime));
        }).WithTags("Files").RequireAuthorization().WithMetadata(new Authorization.PermissionMetadata("Authenticated"));

        // Anonymous on purpose: the token itself is the authorisation (tenant + file, signed, expires after 5 minutes).
        api.MapGet("/files/signed/{token}", async (string token, AppDbContext db, ITenantContext tenant, IFileService files, IDataProtectionProvider protection, HttpContext http,
            CancellationToken ct) =>
        {
            string payload;
            try
            {
                payload = protection.CreateProtector(LinkPurpose).ToTimeLimitedDataProtector().Unprotect(token, out _);
            }
            catch (System.Security.Cryptography.CryptographicException)
            {
                return Results.NotFound();
            }

            if (payload.Split(':') is not [var t, var f] || !Guid.TryParse(t, out var tenantId) || !Guid.TryParse(f, out var fileId)) return Results.NotFound();
            // The signed tenant becomes the scope's tenant (row-level security shows nothing else).
            using var scope = tenant.Enter(tenantId);
            var file = await db.Files.AsNoTracking().FirstOrDefaultAsync(x => x.Id == fileId && x.TenantId == tenantId, ct);
            return file is null ? Results.NotFound() : await ServeAsync(file, files, http, isPublic: false, ct);
        }).WithTags("Files").AllowAnonymous().RequireRateLimiting(Hosting.Setup.PublicReadRateLimit);
    }

    /// <summary>Archived documents go through the document endpoints (document permission); imported workbooks need the import right.</summary>
    private static bool CanRead(FileObject file, ICurrentUser user) => file.Category switch
    {
        FileCategory.Document => false,
        FileCategory.Import => user.Can(Permissions.Catalog.Import),
        _ => true,
    };

    public static async Task<IResult> ServeAsync(FileObject file, IFileService files, HttpContext http, bool isPublic, CancellationToken ct)
    {
        var stream = await files.OpenAsync(file, ct);
        if (stream is null) return Results.NotFound();
        var headers = http.Response.Headers;
        // The stored type comes from the bytes, never from the client; nosniff stops the browser from guessing otherwise.
        headers.XContentTypeOptions = "nosniff";
        headers.ContentSecurityPolicy = "default-src 'none'; img-src 'self'; style-src 'unsafe-inline'; sandbox";
        headers.CacheControl = isPublic ? "public, max-age=31536000, immutable" : "private, no-store";
        headers.ETag = $"\"{file.Sha256}\"";
        var inline = file.ContentType.StartsWith("image/", StringComparison.Ordinal) || file.ContentType == "application/pdf";
        return Results.File(stream, file.ContentType, inline ? null : file.OriginalName);
    }

    /// <summary>Reads one byte past the limit at most: enough for the size check without buffering a huge upload.</summary>
    public static async Task<byte[]> ReadAsync(IFormFile file, long maxBytes, CancellationToken ct)
    {
        await using var input = file.OpenReadStream();
        var buffer = new byte[Math.Min(file.Length, maxBytes + 1)];
        var read = await input.ReadAtLeastAsync(buffer, buffer.Length, throwOnEndOfStream: false, ct);
        return read == buffer.Length ? buffer : buffer[..read];
    }
}
