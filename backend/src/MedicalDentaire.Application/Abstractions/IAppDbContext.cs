using MedicalDentaire.Domain.Audit;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Abstractions;

/// <summary>
/// Write-side access to the database for command handlers. Query handlers use the same sets with
/// AsNoTracking() and project to DTOs. Tenant and soft-delete filters are applied by the context.
/// </summary>
public partial interface IAppDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<User> Users { get; }
    DbSet<Role> Roles { get; }
    DbSet<RolePermission> RolePermissions { get; }
    DbSet<Microsoft.AspNetCore.Identity.IdentityUserRole<Guid>> UserRoles { get; }
    DbSet<RefreshToken> RefreshTokens { get; }
    DbSet<CompanyProfile> CompanyProfiles { get; }
    DbSet<ShowcaseSite> ShowcaseSites { get; }
    DbSet<ShowcaseService> ShowcaseServices { get; }
    DbSet<ContactRequest> ContactRequests { get; }
    DbSet<TenantDomain> TenantDomains { get; }
    DbSet<TaxRate> TaxRates { get; }
    DbSet<PaymentTerm> PaymentTerms { get; }
    DbSet<DocumentSequence> DocumentSequences { get; }
    DbSet<FileObject> Files { get; }
    DbSet<AuditLog> AuditLogs { get; }

    Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry Remove(object entity);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>Gapless document numbers (row-locked counter per tenant, type and year).</summary>
public interface INumberSequence
{
    Task<string> NextAsync(Domain.Settings.DocumentType type, DateOnly date, CancellationToken cancellationToken);
}
