using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Api.Endpoints;

/// <summary>Uploads (receipt photos, logos, product images) and their download, tenant-scoped.</summary>
internal static class FileEndpoints
{
    private static readonly HashSet<string> Allowed = new(StringComparer.OrdinalIgnoreCase) { "image/jpeg", "image/png", "image/webp", "application/pdf" };
    private const long MaxBytes = 8 * 1024 * 1024;

    public static void MapFiles(this IEndpointRouteBuilder api)
    {
        api.MapPost("/files", async (IFormFile file, IFileStorage storage, AppDbContext db, CancellationToken ct) =>
        {
            if (file.Length is 0 or > MaxBytes || !Allowed.Contains(file.ContentType))
            {
                return Results.Problem(statusCode: 400, detail: "Images (JPEG, PNG, WebP) or PDF up to 8 MB.", extensions: new Dictionary<string, object?> { ["code"] = "INVALID_FILE" });
            }

            await using var stream = file.OpenReadStream();
            var key = await storage.SaveAsync(stream, file.FileName, ct);
            var stored = db.StoredFiles.Add(new StoredFile { Key = key, FileName = Path.GetFileName(file.FileName), ContentType = file.ContentType, Size = file.Length }).Entity;
            await db.SaveChangesAsync(ct);
            return Results.Ok(new { stored.Id, stored.FileName });
        }).WithTags("Files").RequireAuthorization().DisableAntiforgery().WithMetadata(new Authorization.PermissionMetadata("Authenticated"));

        api.MapGet("/files/{id:guid}", async (Guid id, IFileStorage storage, AppDbContext db, CancellationToken ct) =>
        {
            var file = await db.StoredFiles.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct);
            var stream = file is null ? null : await storage.OpenAsync(file.Key, ct);
            return stream is null ? Results.NotFound() : Results.File(stream, file!.ContentType, file.FileName);
        }).WithTags("Files").RequireAuthorization().WithMetadata(new Authorization.PermissionMetadata("Authenticated"));
    }
}
