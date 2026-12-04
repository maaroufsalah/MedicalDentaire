using System.Security.Cryptography;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Files;

/// <summary>A file sent by a user, before checks. The original name is only kept as a label, never used as a path.</summary>
public sealed record FileUpload(FileCategory Category, byte[] Content, string? OriginalName, string? EntityType = null, Guid? EntityId = null, string? Variant = null);

/// <summary>Single entry point to keep a file: checks, metadata removal, hash, tenant-scoped key, catalogue row.</summary>
public interface IFileService
{
    /// <summary>Checks and stores an upload; the row is added to the context, the caller saves it with its own change.</summary>
    Task<FileObject> StoreAsync(FileUpload upload, CancellationToken ct);

    /// <summary>Stores a file produced by the platform itself (archived PDF) under a given key.</summary>
    Task<FileObject> StoreGeneratedAsync(string key, FileCategory category, FileKind kind, byte[] content, string originalName,
        string? entityType, Guid? entityId, string? variant, CancellationToken ct);

    /// <summary>Bytes of a file of the current tenant (null when unknown, deleted or missing on disk).</summary>
    Task<byte[]?> ReadAsync(Guid id, CancellationToken ct);

    Task<Stream?> OpenAsync(FileObject file, CancellationToken ct);
}

internal sealed class FileService(IAppDbContext db, IFileStorage storage, ITenantContext tenant, TimeProvider clock) : IFileService
{
    public async Task<FileObject> StoreAsync(FileUpload upload, CancellationToken ct)
    {
        var rule = FileRules.For(upload.Category);
        if (upload.Content.Length == 0 || upload.Content.Length > rule.MaxBytes)
        {
            throw new DomainException("FILE_TOO_LARGE", $"Files of this kind are limited to {rule.MaxBytes / 1024} KB.",
                new Dictionary<string, object?> { ["maxKb"] = rule.MaxBytes / 1024 });
        }

        // The real format, from the bytes: a renamed executable or an SVG is refused whatever its extension or declared type.
        if (FileKinds.Detect(upload.Content) is not { } kind || !rule.Kinds.Contains(kind))
        {
            throw new DomainException("FILE_TYPE_NOT_ALLOWED", "This file format is not accepted here.",
                new Dictionary<string, object?> { ["allowed"] = string.Join(", ", rule.Kinds.Select(k => k.Extension().TrimStart('.').ToUpperInvariant())) });
        }

        var content = MetadataStripper.Strip(kind, upload.Content);
        var tenantId = tenant.TenantId ?? throw new ForbiddenException("No tenant.");
        var key = FileKeys.For(tenantId, upload.Category, kind, upload.EntityType, upload.EntityId, clock.GetUtcNow().UtcDateTime);
        return await SaveAsync(key, upload.Category, kind, content, Label(upload.OriginalName, kind), upload.EntityType, upload.EntityId, upload.Variant, rule.Public, ct);
    }

    public Task<FileObject> StoreGeneratedAsync(string key, FileCategory category, FileKind kind, byte[] content, string originalName,
        string? entityType, Guid? entityId, string? variant, CancellationToken ct) =>
        SaveAsync(key, category, kind, content, originalName, entityType, entityId, variant, FileRules.For(category).Public, ct);

    public async Task<byte[]?> ReadAsync(Guid id, CancellationToken ct)
    {
        var file = await db.Files.AsNoTracking().FirstOrDefaultAsync(f => f.Id == id, ct);
        if (file is null) return null;
        await using var stream = await storage.OpenAsync(file.StorageKey, ct);
        if (stream is null) return null;
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, ct);
        return buffer.ToArray();
    }

    public Task<Stream?> OpenAsync(FileObject file, CancellationToken ct) => storage.OpenAsync(file.StorageKey, ct);

    private async Task<FileObject> SaveAsync(string key, FileCategory category, FileKind kind, byte[] content, string originalName,
        string? entityType, Guid? entityId, string? variant, bool isPublic, CancellationToken ct)
    {
        using (var stream = new MemoryStream(content, writable: false)) await storage.SaveAsync(key, stream, ct);
        return db.Files.Add(new FileObject
        {
            Category = category,
            EntityType = entityType,
            EntityId = entityId,
            Variant = variant,
            StorageKey = key,
            OriginalName = originalName,
            ContentType = kind.ContentType(),
            Size = content.Length,
            Sha256 = Convert.ToHexStringLower(SHA256.HashData(content)),
            IsPublic = isPublic,
        }).Entity;
    }

    /// <summary>Display name only: path parts and control characters dropped, extension forced to the real format.</summary>
    private static string Label(string? name, FileKind kind)
    {
        var baseName = Path.GetFileNameWithoutExtension(Path.GetFileName((name ?? "").Replace('\\', '/')));
        baseName = new string(baseName.Where(c => !char.IsControl(c) && c is not ('/' or '\\' or ':' or '"' or '<' or '>' or '|' or '*' or '?')).ToArray()).Trim();
        if (baseName.Length == 0) baseName = "file";
        return baseName[..Math.Min(baseName.Length, 120)] + kind.Extension();
    }
}
