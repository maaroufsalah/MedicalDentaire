using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Tenancy;
using MedicalDentaire.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace MedicalDentaire.Infrastructure.Persistence.Seeding;

/// <summary>
/// Idempotent demo data for the dev database: one tenant, its legal profile, Moroccan VAT rates,
/// payment terms, the standard roles and one user per role. Safe to run repeatedly.
/// </summary>
public sealed partial class DemoSeeder(AppDbContext db, UserManager<User> users, ITenantContext tenantContext, INumberSequence numbers, Application.Messaging.IDispatcher dispatcher, IConfiguration configuration, IHostEnvironment environment)
{
    public const string DemoTenantSlug = "demo";

    /// <summary>Demo-only password shared by the seeded accounts on the dev database.</summary>
    /// <remarks>Shared environments override it per account with <c>Seed:Passwords:&lt;local part&gt;</c> (env <c>Seed__Passwords__admin</c>...).</remarks>
    public const string DemoPassword = "Demo@2026!";

    /// <summary>
    /// The only environment where seeded passwords may skip the password policy (simple test passwords on the
    /// recette, fictitious data). Production keeps the full policy: there is deliberately no setting to relax it.
    /// </summary>
    public const string RecetteEnvironment = "Recette";

    public static readonly (string Email, string Name, string Role)[] DemoUsers =
    [
        ("admin@demo.ma", "Administrateur Démo", AuthService.AdministratorRole),
        ("magasin@demo.ma", "Magasinier Démo", "Warehouse"),
        ("ventes@demo.ma", "Commercial Démo", "Sales"),
        ("achats@demo.ma", "Acheteur Démo", "Purchasing"),
        ("caisse@demo.ma", "Caissier Démo", "Cashier"),
        ("compta@demo.ma", "Comptable Démo", "Accounting"),
        ("stock@demo.ma", "Responsable stock Démo", "StockManager"),
        ("livreur@demo.ma", "Livreur Démo", "Driver"),
    ];

    public async Task<Tenant> SeedAsync(CancellationToken cancellationToken)
    {
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Slug == DemoTenantSlug, cancellationToken);
        if (tenant is null)
        {
            tenant = new Tenant("Medical Dentaire Démo", DemoTenantSlug);
            db.Tenants.Add(tenant);
            await db.SaveChangesAsync(cancellationToken);
        }

        using var _ = tenantContext.Enter(tenant.Id);
        await SeedCompanyProfileAsync(cancellationToken);
        await SeedReferenceDataAsync(cancellationToken);
        await SeedRolesAsync(tenant.Id, RoleTemplates.Keys, cancellationToken);
        await SeedUsersAsync(tenant.Id, cancellationToken);
        await SeedExtensions(tenant.Id, cancellationToken);
        return tenant;
    }

    /// <summary>Module seeds (catalogue, partners, stock...) plug in here as they are built.</summary>
    private partial Task SeedExtensions(Guid tenantId, CancellationToken cancellationToken);

    private async Task SeedCompanyProfileAsync(CancellationToken cancellationToken)
    {
        if (!await db.CompanyProfiles.AnyAsync(cancellationToken))
        {
            db.CompanyProfiles.Add(new CompanyProfile
            {
                LegalName = "MEDICAL DENTAIRE DEMO SARL",
                TradeName = "Medical Dentaire",
                Ice = "001234567000089",
                IdentifiantFiscal = "12345678",
                Rc = "123456",
                Patente = "34567890",
                Cnss = "9876543",
                Address = "12, Rue des Orangers, Quartier Maârif",
                City = "Casablanca",
                Phone = "+212 522 00 00 00",
                Email = "contact@demo.ma",
                BankName = "Banque Démo",
                Rib = "000 000 0000000000000000 00",
                Sector = Application.Showcase.Sectors.MedicalDental,
            });
            await db.SaveChangesAsync(cancellationToken);
        }
    }

    /// <summary>
    /// What any tenant needs before its first document, in the tenant entered by the caller: Moroccan VAT rates, payment
    /// terms, the default chart of account mappings and the accounting settings. Each part is skipped when already there.
    /// </summary>
    private async Task SeedReferenceDataAsync(CancellationToken cancellationToken)
    {
        if (!await db.TaxRates.AnyAsync(cancellationToken))
        {
            foreach (var (rate, isDefault) in new[] { (20m, true), (14m, false), (10m, false), (7m, false), (0m, false) })
            {
                db.TaxRates.Add(new TaxRate { Code = $"TVA{rate:0}", Name = $"TVA {rate:0} %", Rate = rate, IsDefault = isDefault });
            }
        }

        if (!await db.PaymentTerms.AnyAsync(cancellationToken))
        {
            db.PaymentTerms.AddRange(
                new PaymentTerm { Name = "Comptant", Days = 0 },
                new PaymentTerm { Name = "30 jours", Days = 30 },
                new PaymentTerm { Name = "60 jours", Days = 60 },
                new PaymentTerm { Name = "30 jours fin de mois", Days = 30, EndOfMonth = true });
        }

        await db.SaveChangesAsync(cancellationToken);

        // Usual CGNC accounts (COMPTA-MA-01): every key missing gets its default, to be validated by the accountant.
        var rates = await db.TaxRates.Select(t => t.Rate).ToListAsync(cancellationToken);
        var mapped = await db.AccountMappings.Select(m => m.Key).ToListAsync(cancellationToken);
        foreach (var (key, _, account, _) in Application.Accounting.AccountCatalog.All(rates).Where(k => !mapped.Contains(k.Key)))
        {
            db.AccountMappings.Add(new Domain.Accounting.AccountMapping { Key = key, Account = account });
        }

        if (!await db.AccountingSettings.AnyAsync(cancellationToken)) db.AccountingSettings.Add(new Domain.Accounting.AccountingSettings());
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Default role templates. Administrators get everything implicitly (see AuthService).</summary>
    public static readonly Dictionary<string, string[]> RoleTemplates = new(StringComparer.Ordinal)
    {
        [AuthService.AdministratorRole] = [],
        ["Warehouse"] =
        [
            Permissions.Dashboard.View, Permissions.Catalog.View, Permissions.Catalog.PrintLabels, Permissions.Partners.View,
            Permissions.Stock.View, Permissions.Stock.Transfer, Permissions.Stock.Count, Permissions.Stock.Recall,
            Permissions.Purchasing.View, Permissions.Purchasing.Receive, Permissions.Purchasing.ValidateReceipt, Permissions.Sales.View, Permissions.Sales.Deliver,
            Permissions.Deliveries.View, Permissions.Deliveries.Manage,
        ],
        // Responsable stock: validates counts and adjustments drafted by the warehouse team.
        ["StockManager"] =
        [
            Permissions.Dashboard.View, Permissions.Catalog.View, Permissions.Catalog.PrintLabels, Permissions.Partners.View,
            Permissions.Stock.View, Permissions.Stock.Adjust, Permissions.Stock.ValidateAdjustment, Permissions.Stock.Transfer,
            Permissions.Stock.Count, Permissions.Stock.ValidateCount, Permissions.Stock.ViewValuation, Permissions.Stock.Recall,
            Permissions.Purchasing.View, Permissions.Purchasing.Receive, Permissions.Purchasing.ValidateReceipt, Permissions.Sales.View, Permissions.Sales.Deliver,
        ],
        ["Sales"] =
        [
            Permissions.Dashboard.View, Permissions.Catalog.View, Permissions.Partners.View, Permissions.Partners.Manage,
            Permissions.Stock.View, Permissions.Sales.View, Permissions.Sales.ManageQuotes, Permissions.Sales.ManageOrders,
            Permissions.Sales.Deliver, Permissions.Sales.Invoice, Permissions.Sales.CreditNote, Permissions.Payments.View, Permissions.Payments.Collect,
            Permissions.Deliveries.View, Permissions.Deliveries.Manage, Permissions.Mail.Send, Permissions.Sales.Dunning,
            Permissions.ContactRequests.View, Permissions.ContactRequests.Manage,
        ],
        ["Purchasing"] =
        [
            Permissions.Dashboard.View, Permissions.Catalog.View, Permissions.Catalog.Manage, Permissions.Partners.View,
            Permissions.Partners.Manage, Permissions.Stock.View, Permissions.Purchasing.View, Permissions.Purchasing.ManageOrders,
            Permissions.Purchasing.Receive, Permissions.Purchasing.ValidateReceipt, Permissions.Purchasing.ManageInvoices,
            Permissions.Purchasing.ManageReturns, Permissions.Payments.View, Permissions.Payments.Disburse, Permissions.Mail.Send,
        ],
        ["Cashier"] =
        [
            Permissions.Dashboard.View, Permissions.Catalog.View, Permissions.Partners.View, Permissions.Stock.View, Permissions.Sales.View,
            Permissions.Payments.View, Permissions.Payments.Collect, Permissions.Cash.View, Permissions.Cash.Operate, Permissions.Cash.Pos, Permissions.Cash.PosReturn,
            Permissions.Deliveries.View, Permissions.Deliveries.Remit,
        ],
        // Matches the permissions recommended in the accountant guide of the knowledge base.
        ["Accounting"] =
        [
            // Catalog.View: supplier invoices and credit notes are entered by scanning or picking products.
            Permissions.Dashboard.View, Permissions.Catalog.View, Permissions.Partners.View, Permissions.Stock.View, Permissions.Stock.ViewValuation,
            Permissions.Purchasing.View, Permissions.Purchasing.ManageInvoices, Permissions.Sales.View, Permissions.Sales.Invoice,
            Permissions.Sales.CreditNote, Permissions.Sales.ValidateCreditNote, Permissions.Payments.View, Permissions.Payments.Collect, Permissions.Payments.Disburse,
            Permissions.Cash.View, Permissions.Audit.View, Permissions.Settings.View, Permissions.Deliveries.View, Permissions.Deliveries.Remit,
            Permissions.Accounting.View, Permissions.Accounting.ClosePeriod, Permissions.Mail.Send, Permissions.Sales.Dunning,
        ],
        // Livreur: his own route only (« Ma tournée »), nothing else.
        ["Driver"] = [Permissions.Deliveries.Drive],
    };

    /// <summary>Creates the listed role templates of <paramref name="tenantId"/> (entered by the caller) and completes their permissions.</summary>
    private async Task SeedRolesAsync(Guid tenantId, IEnumerable<string> roleNames, CancellationToken cancellationToken)
    {
        foreach (var name in roleNames)
        {
            var permissions = RoleTemplates[name];
            var normalized = name.ToUpperInvariant();
            var role = await db.Roles.Include(r => r.Permissions).FirstOrDefaultAsync(r => r.NormalizedName == normalized, cancellationToken);
            if (role is null)
            {
                role = new Role { Name = name, NormalizedName = normalized, TenantId = tenantId, IsSystem = name == AuthService.AdministratorRole };
                db.Roles.Add(role);
            }

            foreach (var permission in permissions.Where(p => role.Permissions.All(x => x.Permission != p)))
            {
                role.Permissions.Add(new RolePermission { RoleId = role.Id, Permission = permission, TenantId = tenantId });
            }
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private async Task SeedUsersAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var recette = environment.IsEnvironment(RecetteEnvironment);
        var resetPasswords = recette && configuration.GetValue("Seed:ResetPasswords", false);
        foreach (var (defaultEmail, fullName, roleName) in DemoUsers)
        {
            var local = defaultEmail.Split('@')[0];
            var password = configuration[$"Seed:Passwords:{local}"];
            if (string.IsNullOrEmpty(password)) password = DemoPassword;
            // The administrator's sign-in address can be chosen per environment (Seed:AdminEmail).
            var email = local == "admin" && !string.IsNullOrWhiteSpace(configuration["Seed:AdminEmail"]) ? configuration["Seed:AdminEmail"]!.Trim() : defaultEmail;

            var existing = await FindUserAsync(email, cancellationToken);
            if (existing is null && !string.Equals(email, defaultEmail, StringComparison.OrdinalIgnoreCase))
            {
                existing = await FindUserAsync(defaultEmail, cancellationToken);
                if (existing is not null)
                {
                    Ensure(await users.SetEmailAsync(existing, email));
                    Ensure(await users.SetUserNameAsync(existing, email));
                }
            }

            if (existing is not null)
            {
                if (resetPasswords) await SetPasswordAsync(existing, password, recette);
                continue;
            }

            await CreateUserAsync(tenantId, email, fullName, roleName, password, recette, cancellationToken);
        }
    }

    /// <summary>
    /// New confirmed account in <paramref name="tenantId"/> with one role of that tenant (entered by the caller).
    /// <paramref name="skipPolicy"/> (Recette only) stores a simple test password without the password policy.
    /// </summary>
    private async Task CreateUserAsync(Guid tenantId, string email, string fullName, string roleName, string password, bool skipPolicy, CancellationToken cancellationToken)
    {
        var user = new User { TenantId = tenantId, Email = email, UserName = email, FullName = fullName, EmailConfirmed = true };
        if (skipPolicy)
        {
            user.PasswordHash = users.PasswordHasher.HashPassword(user, password);
            Ensure(await users.CreateAsync(user));
        }
        else
        {
            Ensure(await users.CreateAsync(user, password));
        }

        var role = await db.Roles.FirstAsync(r => r.NormalizedName == roleName.ToUpperInvariant(), cancellationToken);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = role.Id });
        await db.SaveChangesAsync(cancellationToken);
    }

    private Task<User?> FindUserAsync(string email, CancellationToken cancellationToken) =>
        db.Users.IgnoreQueryFilters([AppDbContext.TenantFilter]).FirstOrDefaultAsync(u => u.NormalizedEmail == email.ToUpperInvariant(), cancellationToken);

    /// <summary>Recette only: re-applies the configured password and clears any lockout.</summary>
    private async Task SetPasswordAsync(User user, string password, bool skipPolicy)
    {
        if (skipPolicy)
        {
            user.PasswordHash = users.PasswordHasher.HashPassword(user, password);
            Ensure(await users.UpdateSecurityStampAsync(user));
        }
        else
        {
            Ensure(await users.RemovePasswordAsync(user));
            Ensure(await users.AddPasswordAsync(user, password));
        }

        await users.SetLockoutEndDateAsync(user, null);
        await users.ResetAccessFailedCountAsync(user);
    }

    private static void Ensure(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}
