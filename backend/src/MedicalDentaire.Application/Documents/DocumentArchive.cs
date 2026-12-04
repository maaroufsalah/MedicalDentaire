using System.Security.Cryptography;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain;
using MedicalDentaire.Application.Files;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Documents;

/// <summary>
/// Immutable copies of validated business documents (« documents/{type}/{yyyy}/{numéro}.pdf »): what was issued is what
/// is served again, even after the logo, the address or the template changed.
/// </summary>
public interface IDocumentArchive
{
    Task<DocumentFile?> FindAsync(PrintableType type, Guid id, DocumentLanguage language, CancellationToken ct);

    /// <summary>Keeps the rendered file and returns it; when another request archived it first, that copy wins.</summary>
    Task<DocumentFile> StoreAsync(PrintableType type, Guid id, DocumentLanguage language, DateOnly date, string number, DocumentFile file, CancellationToken ct);
}

internal sealed class DocumentArchive(IAppDbContext db, IFileService files, ITenantContext tenant) : IDocumentArchive
{
    /// <summary>Documents with legal or contractual value. Statements and delivery slips are working prints, always fresh.</summary>
    public static bool IsArchived(PrintableType type) => type is PrintableType.Quote or PrintableType.SalesOrder or PrintableType.DeliveryNote
        or PrintableType.Invoice or PrintableType.CreditNote or PrintableType.PurchaseOrder or PrintableType.GoodsReceipt
        or PrintableType.SupplierCreditNote or PrintableType.PosTicket;

    public static string Language(DocumentLanguage language) => language switch { DocumentLanguage.Ar => "ar", DocumentLanguage.ArFr => "ar-fr", _ => "fr" };

    public async Task<DocumentFile?> FindAsync(PrintableType type, Guid id, DocumentLanguage language, CancellationToken ct)
    {
        var entityType = type.ToString();
        var variant = Language(language);
        var file = await db.Files.AsNoTracking()
            .FirstOrDefaultAsync(f => f.Category == FileCategory.Document && f.EntityType == entityType && f.EntityId == id && f.Variant == variant, ct);
        if (file is null) return null;
        await using var stream = await files.OpenAsync(file, ct);
        if (stream is null) return null;
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();

        // A copy that no longer matches its hash was altered on disk: refuse it rather than serve a forged document.
        if (!string.Equals(Convert.ToHexStringLower(SHA256.HashData(bytes)), file.Sha256, StringComparison.Ordinal))
        {
            throw new DomainException("DOCUMENT_ARCHIVE_ALTERED", "The archived copy of this document does not match its fingerprint.");
        }

        return new DocumentFile(bytes, file.OriginalName);
    }

    public async Task<DocumentFile> StoreAsync(PrintableType type, Guid id, DocumentLanguage language, DateOnly date, string number, DocumentFile file, CancellationToken ct)
    {
        var tenantId = tenant.TenantId ?? throw new ForbiddenException("No tenant.");
        var variant = Language(language);
        var key = FileKeys.Document(tenantId, type.ToString(), date, number, variant);
        FileObject row;
        try
        {
            row = await files.StoreGeneratedAsync(key, FileCategory.Document, FileKind.Pdf, file.Content, file.FileName, type.ToString(), id, variant, ct);
        }
        catch (IOException)
        {
            // Another request is archiving the same document right now: serve its copy once it is recorded.
            return await WaitForOtherAsync(type, id, language, ct) ?? file;
        }

        try
        {
            await db.SaveChangesAsync(ct);
            return file;
        }
        catch (DbUpdateException)
        {
            db.Files.Entry(row).State = EntityState.Detached;
            return await WaitForOtherAsync(type, id, language, ct) ?? file;
        }
    }

    private async Task<DocumentFile?> WaitForOtherAsync(PrintableType type, Guid id, DocumentLanguage language, CancellationToken ct)
    {
        for (var attempt = 0; attempt < 5; attempt++)
        {
            if (await FindAsync(type, id, language, ct) is { } found) return found;
            await Task.Delay(200, ct);
        }

        return null;
    }
}
