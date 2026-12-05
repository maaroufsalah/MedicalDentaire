using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Tenancy;

/// <summary>Calls the SECURITY DEFINER lookups created by the RowLevelSecurity migration (<see cref="TenantRlsSql"/>).</summary>
internal sealed class TenantDirectory(AppDbContext db) : ITenantDirectory
{
    public Task<Guid?> TenantOfUserEmailAsync(string normalizedEmail, CancellationToken cancellationToken) =>
        Scalar(db.Database.SqlQuery<Guid?>($"SELECT md_tenant_of_user_email({normalizedEmail}) AS \"Value\""), cancellationToken);

    public Task<Guid?> TenantOfUserAsync(Guid userId, CancellationToken cancellationToken) =>
        Scalar(db.Database.SqlQuery<Guid?>($"SELECT md_tenant_of_user({userId}) AS \"Value\""), cancellationToken);

    public Task<Guid?> TenantOfPublicFileAsync(Guid fileId, CancellationToken cancellationToken) =>
        Scalar(db.Database.SqlQuery<Guid?>($"SELECT md_tenant_of_public_file({fileId}) AS \"Value\""), cancellationToken);

    public Task<Guid?> TenantOfHostAsync(string normalizedHost, CancellationToken cancellationToken) =>
        Scalar(db.Database.SqlQuery<Guid?>($"SELECT md_tenant_of_host({normalizedHost}) AS \"Value\""), cancellationToken);

    public async Task<IReadOnlyList<DueEmail>> DueOutboundEmailsAsync(DateTime now, int limit, CancellationToken cancellationToken)
    {
        // One text column ("id:tenant") keeps the mapping trivial for SqlQuery.
        var rows = await db.Database
            .SqlQuery<string>($"SELECT email_id::text || ':' || email_tenant_id::text AS \"Value\" FROM md_due_outbound_emails({now}, {limit})")
            .ToListAsync(cancellationToken);
        return rows.Select(r => r.Split(':')).Select(p => new DueEmail(Guid.Parse(p[0]), Guid.Parse(p[1]))).ToList();
    }

    private static async Task<Guid?> Scalar(IQueryable<Guid?> query, CancellationToken cancellationToken) =>
        (await query.ToListAsync(cancellationToken)).FirstOrDefault();
}
