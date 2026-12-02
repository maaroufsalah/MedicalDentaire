using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Persistence;

/// <summary>
/// Takes the next number under SELECT ... FOR UPDATE, inside the caller's transaction: two
/// concurrent invoices wait for each other instead of getting the same number, and a rolled
/// back document gives its number back (gapless numbering for legal documents).
/// </summary>
internal sealed class NumberSequence(AppDbContext db, ITenantContext tenant) : INumberSequence
{
    public async Task<string> NextAsync(DocumentType type, DateOnly date, CancellationToken cancellationToken)
    {
        var tenantId = tenant.TenantId ?? throw new InvalidOperationException("No tenant in scope.");
        var typeName = type.ToString();
        var year = date.Year;

        var sequence = await Lock(tenantId, typeName, year, cancellationToken);
        if (sequence is null)
        {
            // First document of the year: create the counter, then lock it like any other.
            await db.Database.ExecuteSqlInterpolatedAsync($"""
                INSERT INTO document_sequences (id, tenant_id, document_type, year, prefix, next_number, padding, created_at)
                VALUES ({Guid.CreateVersion7()}, {tenantId}, {typeName}, {year}, {DocumentSequence.DefaultPrefix(type)}, 1, {(type == DocumentType.InternalBarcode ? 10 : 5)}, now())
                ON CONFLICT (tenant_id, document_type, year) DO NOTHING
                """, cancellationToken);
            sequence = await Lock(tenantId, typeName, year, cancellationToken)
                ?? throw new InvalidOperationException("Sequence could not be created.");
        }

        var number = sequence.Take();
        // Inside a transaction the row stays locked until commit and the caller's own SaveChanges writes the
        // counter with the document: flushing here would only add a round-trip per document.
        if (db.Database.CurrentTransaction is null) await db.SaveChangesAsync(cancellationToken);
        return number;
    }

    private Task<DocumentSequence?> Lock(Guid tenantId, string type, int year, CancellationToken cancellationToken) =>
        db.DocumentSequences
            .FromSqlInterpolated($"SELECT * FROM document_sequences WHERE tenant_id = {tenantId} AND document_type = {type} AND year = {year} FOR UPDATE")
            .AsTracking()
            .FirstOrDefaultAsync(cancellationToken);
}
