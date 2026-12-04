using System.Buffers.Binary;
using System.IO.Compression;
using MedicalDentaire.Domain.Settings;

namespace MedicalDentaire.Application.Files;

/// <summary>Formats the platform accepts, recognised from their first bytes (never from the extension or the browser's type).</summary>
public enum FileKind { Png, Jpeg, Webp, Pdf, Xlsx, Ico }

public static class FileKinds
{
    public static string ContentType(this FileKind kind) => kind switch
    {
        FileKind.Png => "image/png",
        FileKind.Jpeg => "image/jpeg",
        FileKind.Webp => "image/webp",
        FileKind.Pdf => "application/pdf",
        FileKind.Xlsx => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        FileKind.Ico => "image/x-icon",
        _ => "application/octet-stream",
    };

    public static string Extension(this FileKind kind) => kind switch
    {
        FileKind.Png => ".png",
        FileKind.Jpeg => ".jpg",
        FileKind.Webp => ".webp",
        FileKind.Pdf => ".pdf",
        FileKind.Xlsx => ".xlsx",
        FileKind.Ico => ".ico",
        _ => ".bin",
    };

    public static bool IsImage(this FileKind kind) => kind is FileKind.Png or FileKind.Jpeg or FileKind.Webp or FileKind.Ico;

    /// <summary>
    /// The real format of the bytes, or null. SVG is never recognised on purpose: a user-supplied SVG can carry
    /// scripts (XSS) when opened from our origin. Executables, archives other than a real XLSX workbook, HTML… are null.
    /// </summary>
    public static FileKind? Detect(ReadOnlySpan<byte> b)
    {
        if (b.Length >= 8 && b[..8].SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A })) return FileKind.Png;
        if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return FileKind.Jpeg;
        if (b.Length >= 12 && b[..4].SequenceEqual("RIFF"u8) && b[8..12].SequenceEqual("WEBP"u8)) return FileKind.Webp;
        if (b.Length >= 5 && b[..5].SequenceEqual("%PDF-"u8)) return FileKind.Pdf;
        if (b.Length >= 6 && b[0] == 0 && b[1] == 0 && b[2] == 1 && b[3] == 0 && BinaryPrimitives.ReadUInt16LittleEndian(b[4..6]) is > 0 and < 256) return FileKind.Ico;
        if (b.Length >= 4 && b[..4].SequenceEqual(new byte[] { 0x50, 0x4B, 0x03, 0x04 }) && IsWorkbook(b)) return FileKind.Xlsx;
        return null;
    }

    /// <summary>A ZIP is only accepted when it really is an Excel workbook (no macro part): not any archive renamed .xlsx.</summary>
    private static bool IsWorkbook(ReadOnlySpan<byte> bytes)
    {
        try
        {
            using var zip = new ZipArchive(new MemoryStream(bytes.ToArray(), writable: false), ZipArchiveMode.Read);
            var names = zip.Entries.Select(e => e.FullName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            return names.Contains("[Content_Types].xml") && names.Contains("xl/workbook.xml") && !names.Contains("xl/vbaProject.bin");
        }
        catch (InvalidDataException)
        {
            return false;
        }
    }
}

/// <summary>What each category accepts and how big it may be.</summary>
public static class FileRules
{
    public sealed record Rule(IReadOnlySet<FileKind> Kinds, long MaxBytes, bool Public);

    private const long Mb = 1024 * 1024;

    private static readonly Dictionary<FileCategory, Rule> Rules = new()
    {
        [FileCategory.Branding] = new(new HashSet<FileKind> { FileKind.Png, FileKind.Jpeg, FileKind.Webp, FileKind.Ico }, 2 * Mb, true),
        [FileCategory.Showcase] = new(new HashSet<FileKind> { FileKind.Png, FileKind.Jpeg, FileKind.Webp }, 4 * Mb, true),
        [FileCategory.ProductImage] = new(new HashSet<FileKind> { FileKind.Png, FileKind.Jpeg, FileKind.Webp }, 4 * Mb, true),
        [FileCategory.Attachment] = new(new HashSet<FileKind> { FileKind.Png, FileKind.Jpeg, FileKind.Webp, FileKind.Pdf }, 8 * Mb, false),
        [FileCategory.Import] = new(new HashSet<FileKind> { FileKind.Xlsx }, 10 * Mb, false),
        [FileCategory.Document] = new(new HashSet<FileKind> { FileKind.Pdf }, 20 * Mb, false),
        [FileCategory.Export] = new(new HashSet<FileKind> { FileKind.Xlsx, FileKind.Pdf }, 50 * Mb, false),
    };

    public static Rule For(FileCategory category) => Rules[category];

    /// <summary>Largest upload any category takes: endpoints stop reading past it.</summary>
    public static long MaxUploadBytes => Rules.Values.Max(r => r.MaxBytes);
}

/// <summary>
/// Storage keys, always built by the platform: the tenant first (isolation on disk), then the category folder, and a
/// random Guid file name — never the name typed by the user. Archived documents are named after their number, which the
/// platform generates too.
/// </summary>
public static class FileKeys
{
    public static string Tenant(Guid tenantId) => $"tenants/{tenantId:D}";

    public static string For(Guid tenantId, FileCategory category, FileKind kind, string? entityType, Guid? entityId, DateTime now) =>
        $"{Tenant(tenantId)}/{Folder(category, entityType, entityId, now)}/{Guid.CreateVersion7():N}{kind.Extension()}";

    public static string Document(Guid tenantId, string documentType, DateOnly date, string number, string language) =>
        $"{Tenant(tenantId)}/documents/{Slug(documentType)}/{date.Year:D4}/{Safe(number)}{(language == "fr" ? "" : "." + Slug(language))}.pdf";

    public static string Exports(Guid tenantId) => $"{Tenant(tenantId)}/exports/";

    private static string Folder(FileCategory category, string? entityType, Guid? entityId, DateTime now) => category switch
    {
        FileCategory.Branding => "branding",
        FileCategory.Showcase => "vitrine",
        FileCategory.ProductImage when entityId is { } id => $"products/{id:D}/images",
        FileCategory.ProductImage => "products/unassigned/images",
        FileCategory.Attachment when entityId is { } id && !string.IsNullOrWhiteSpace(entityType) => $"attachments/{Slug(entityType)}/{id:D}",
        FileCategory.Attachment => $"attachments/unassigned/{now:yyyy-MM}",
        FileCategory.Import => $"imports/{now:yyyy-MM}",
        FileCategory.Export => "exports",
        FileCategory.Document => "documents/other",
        _ => "other",
    };

    /// <summary>Lower-case letters, digits and dashes only: no dot, slash or « .. » can reach the path.</summary>
    public static string Slug(string value)
    {
        var chars = value.Trim().Select(c => char.IsAsciiLetterOrDigit(c) ? char.ToLowerInvariant(c) : '-').ToArray();
        var slug = string.Join('-', new string(chars).Split('-', StringSplitOptions.RemoveEmptyEntries));
        return slug.Length == 0 ? "x" : slug[..Math.Min(slug.Length, 60)];
    }

    private static string Safe(string number)
    {
        var s = string.Concat(number.Select(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' ? c : '_'));
        return s.Length == 0 ? Guid.CreateVersion7().ToString("N") : s[..Math.Min(s.Length, 80)];
    }
}
