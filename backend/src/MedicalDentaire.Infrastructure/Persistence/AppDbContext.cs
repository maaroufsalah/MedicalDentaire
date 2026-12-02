
using System.Reflection;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Audit;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace MedicalDentaire.Infrastructure.Persistence;

/// <summary>
/// Single EF Core context. Every <see cref="ITenantOwned"/> entity gets a named "Tenant" query
/// filter; when no tenant is set the filter matches nothing (fail closed), so a missing tenant
/// can never leak another tenant's rows.
/// </summary>
public sealed partial class AppDbContext(
    DbContextOptions<AppDbContext> options,
    ITenantContext tenantContext,
    ICurrentUser currentUser,
    AuditCollector auditCollector)
    : IdentityDbContext<User, Role, Guid, IdentityUserClaim<Guid>, IdentityUserRole<Guid>, IdentityUserLogin<Guid>,
        IdentityRoleClaim<Guid>, IdentityUserToken<Guid>>(options), IAppDbContext, IUnitOfWork
{
    public const string TenantFilter = "Tenant";
    public const string SoftDeleteFilter = "SoftDelete";

    /// <summary>Read by the query filters at execution time (one value per context instance).</summary>
    internal Guid CurrentTenantId => tenantContext.TenantId ?? Guid.Empty;

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<RolePermission> RolePermissions => Set<RolePermission>();
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();
    public DbSet<CompanyProfile> CompanyProfiles => Set<CompanyProfile>();
    public DbSet<TaxRate> TaxRates => Set<TaxRate>();
    public DbSet<PaymentTerm> PaymentTerms => Set<PaymentTerm>();
    public DbSet<DocumentSequence> DocumentSequences => Set<DocumentSequence>();
    public DbSet<StoredFile> StoredFiles => Set<StoredFile>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Enums as readable strings; money as numeric(18,4) (quantities narrowed to 18,3 below).
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(40);
        configurationBuilder.Properties<decimal>().HavePrecision(18, 4);
        configurationBuilder.Properties<string>().HaveMaxLength(500);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        ConfigureIdentity(builder);

        foreach (var entityType in builder.Model.GetEntityTypes().Where(t => t.BaseType is null).ToList())
        {
            var clr = entityType.ClrType;
            if (typeof(ITenantOwned).IsAssignableFrom(clr))
            {
                ApplyTenantFilterMethod.MakeGenericMethod(clr).Invoke(this, [builder]);
                builder.Entity(clr).HasIndex(nameof(ITenantOwned.TenantId));
            }

            if (typeof(ISoftDeletable).IsAssignableFrom(clr))
            {
                ApplySoftDeleteFilterMethod.MakeGenericMethod(clr).Invoke(null, [builder]);
            }
        }

        foreach (var property in builder.Model.GetEntityTypes().SelectMany(t => t.GetProperties())
                     .Where(p => p.ClrType == typeof(decimal) || p.ClrType == typeof(decimal?)))
        {
            if (IsQuantity(property.Name))
            {
                property.SetPrecision(18);
                property.SetScale(3);
            }
        }

        // ON DELETE RESTRICT everywhere: nothing disappears behind the application's back.
        // Lines of draft documents are removed through their aggregate (ClientCascade, set in configurations).
        foreach (var foreignKey in builder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
        {
            if (foreignKey.DeleteBehavior != DeleteBehavior.ClientCascade)
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }
    }

    private static bool IsQuantity(string name) =>
        name.Contains("Quantity", StringComparison.Ordinal) || name is "OnHand" or "Reserved" or "MinStock" or "MaxStock"
            or "ExpectedQty" or "CountedQty" or "MinQuantity";

    private static readonly MethodInfo ApplyTenantFilterMethod =
        typeof(AppDbContext).GetMethod(nameof(ApplyTenantFilter), BindingFlags.NonPublic | BindingFlags.Instance)!;

    private static readonly MethodInfo ApplySoftDeleteFilterMethod =
        typeof(AppDbContext).GetMethod(nameof(ApplySoftDeleteFilter), BindingFlags.NonPublic | BindingFlags.Static)!;

    private void ApplyTenantFilter<T>(ModelBuilder builder) where T : class, ITenantOwned =>
        builder.Entity<T>().HasQueryFilter(TenantFilter, e => e.TenantId == CurrentTenantId);

    private static void ApplySoftDeleteFilter<T>(ModelBuilder builder) where T : class, ISoftDeletable =>
        builder.Entity<T>().HasQueryFilter(SoftDeleteFilter, e => !e.IsDeleted);

    private static void ConfigureIdentity(ModelBuilder builder)
    {
        builder.Entity<User>(b =>
        {
            b.ToTable("users");
            b.Property(u => u.FullName).HasMaxLength(200);
            b.Property(u => u.PreferredLocale).HasMaxLength(5);
            b.Property(u => u.PreferredTheme).HasMaxLength(10);
        });
        builder.Entity<Role>(b =>
        {
            b.ToTable("roles");
            // Role names are unique per tenant, not globally.
            b.HasIndex(r => r.NormalizedName).HasDatabaseName("RoleNameIndex").IsUnique(false);
            b.HasIndex(r => new { r.TenantId, r.NormalizedName }).IsUnique();
            b.HasMany(r => r.Permissions).WithOne().HasForeignKey(p => p.RoleId).OnDelete(DeleteBehavior.ClientCascade);
        });
        builder.Entity<RolePermission>(b =>
        {
            b.ToTable("role_permissions");
            b.HasKey(p => new { p.RoleId, p.Permission });
            b.Property(p => p.Permission).HasMaxLength(100);
        });
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims");
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampEntities();
        auditCollector.Collect(this, currentUser, tenantContext);
        return await base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges() =>
        throw new NotSupportedException("Use SaveChangesAsync.");

    private void StampEntities()
    {
        var now = DateTime.UtcNow;
        var userId = currentUser.UserId;
        foreach (var entry in ChangeTracker.Entries())
        {
            if (entry.Entity is ITenantOwned owned)
            {
                if (entry.State == EntityState.Added && owned.TenantId == Guid.Empty)
                {
                    owned.TenantId = tenantContext.TenantId
                        ?? throw new InvalidOperationException($"No tenant in scope to create {entry.Entity.GetType().Name}.");
                }
                else if (entry.State == EntityState.Modified
                         // Compare values, not the IsModified flag: Identity's store calls Update() which flags every column.
                         && !Equals(entry.Property(nameof(ITenantOwned.TenantId)).OriginalValue, owned.TenantId))
                {
                    throw new InvalidOperationException("TenantId cannot be changed.");
                }
            }

            if (entry is { State: EntityState.Deleted, Entity: ISoftDeletable deletable })
            {
                entry.State = EntityState.Modified;
                deletable.IsDeleted = true;
                deletable.DeletedAt = now;
                deletable.DeletedBy = userId;
            }

            if (entry.Entity is IAuditable auditable)
            {
                if (entry.State == EntityState.Added)
                {
                    auditable.CreatedAt = now;
                    auditable.CreatedBy ??= userId;
                }
                else if (entry.State == EntityState.Modified)
                {
                    auditable.UpdatedAt = now;
                    auditable.UpdatedBy = userId;
                }
            }
        }
    }

    public async Task<ITransaction?> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        if (Database.CurrentTransaction is not null) return null;
        var transaction = await Database.BeginTransactionAsync(cancellationToken);
        return new EfTransaction(transaction);
    }

    private sealed class EfTransaction(IDbContextTransaction inner) : ITransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken) => inner.CommitAsync(cancellationToken);
        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}

