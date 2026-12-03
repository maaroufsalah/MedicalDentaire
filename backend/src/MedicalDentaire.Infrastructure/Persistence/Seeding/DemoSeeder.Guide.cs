using MedicalDentaire.Infrastructure.Identity;
using MedicalDentaire.Domain.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace MedicalDentaire.Infrastructure.Persistence.Seeding;

/// <summary>
/// Tenant of the demo guide (docs/recette/SCENARIO.md §0): wiped and recreated on demand so the guide always starts
/// from the same empty company, while the "demo" tenant used by the end-to-end tests is never touched.
/// </summary>
public sealed partial class DemoSeeder
{
    public const string GuideTenantSlug = "guide";
    public const string GuideTenantName = "Démo Guide";
    public const string GuideAdminEmail = "admin@md-guide.test";

    /// <summary>The guide creates the driver role itself (a step of its scenario), so the starting state has every other template.</summary>
    public static IReadOnlyList<string> GuideRoles => RoleTemplates.Keys.Where(r => r != "Driver").ToList();

    /// <summary>
    /// Purges every row of the guide tenant and recreates its starting state, in one transaction: either the guide gets
    /// a clean company or nothing changes. <paramref name="password"/> is the one password of the guide's accounts.
    /// </summary>
    public async Task<Tenant> ResetGuideAsync(string password, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var existing = await db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Slug == GuideTenantSlug, ct);
        if (existing is not null) await TenantPurge.PurgeAsync(db, existing.Id, existing.Slug, ct);
        db.ChangeTracker.Clear();

        var tenant = new Tenant(GuideTenantName, GuideTenantSlug);
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync(ct);

        using (tenantContext.Enter(tenant.Id))
        {
            // No company profile, product, partner, price list or document: the guide enters them step by step.
            await SeedReferenceDataAsync(ct);
            await SeedRolesAsync(tenant.Id, GuideRoles, ct);
            await CreateUserAsync(tenant.Id, GuideAdminEmail, "Administrateur Guide", AuthService.AdministratorRole, password,
                environment.IsEnvironment(RecetteEnvironment), ct);
            db.Warehouses.Add(MainWarehouse());
            await db.SaveChangesAsync(ct);
            await SeedCashRegisterAsync(ct);
        }

        await transaction.CommitAsync(ct);
        return tenant;
    }
}
