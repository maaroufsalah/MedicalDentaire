using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Persistence.Seeding;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class GuideResetTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private sealed record Named(Guid Id, string Name);
    private sealed record Role(Guid Id, string Name);
    private sealed record Warehouse(Guid Id, string Code, string Name, List<Location> Locations);
    private sealed record Location(Guid Id, string Code, string Kind, bool IsDefault);
    private sealed record TaxRate(decimal Rate, bool IsDefault);
    private sealed record Register(string Code);
    private sealed record Product(Guid Id, List<Variant> Variants);
    private sealed record Variant(Guid Id);

    private async Task<Guid> ResetAsync()
    {
        // A DbTool operation: migration role (it lifts the append-only triggers inside its transaction).
        using var scope = factory.OwnerServices.CreateScope();
        return (await scope.ServiceProvider.GetRequiredService<DemoSeeder>().ResetGuideAsync(DemoSeeder.DemoPassword, Ct)).Id;
    }

    /// <summary>Rows per table carrying a tenant id, read from the database itself (not the EF model) so a table the model misses still shows.</summary>
    private async Task<Dictionary<string, long>> RowsByTableAsync(Guid tenantId)
    {
        await using var connection = new NpgsqlConnection(factory.OwnerConnectionString);
        await connection.OpenAsync(Ct);
        var tables = new List<string>();
        await using (var list = new NpgsqlCommand(
                         "SELECT table_name FROM information_schema.columns WHERE table_schema = current_schema() AND column_name = 'tenant_id' ORDER BY table_name", connection))
        await using (var reader = await list.ExecuteReaderAsync(Ct))
        {
            while (await reader.ReadAsync(Ct)) tables.Add(reader.GetString(0));
        }

        tables.Should().HaveCountGreaterThan(50, "every business table carries the tenant id");
        var rows = new Dictionary<string, long>();
        foreach (var table in tables)
        {
            await using var count = new NpgsqlCommand($"SELECT count(*) FROM \"{table}\" WHERE tenant_id = @t", connection);
            count.Parameters.AddWithValue("t", tenantId);
            rows[table] = (long)(await count.ExecuteScalarAsync(Ct))!;
        }

        // Identity link tables carry no tenant id: counted through the tenant's users.
        await using var links = new NpgsqlCommand("SELECT count(*) FROM user_roles ur JOIN users u ON u.id = ur.user_id WHERE u.tenant_id = @t", connection);
        links.Parameters.AddWithValue("t", tenantId);
        rows["user_roles"] = (long)(await links.ExecuteScalarAsync(Ct))!;
        return rows;
    }

    private async Task<Guid> DemoTenantIdAsync()
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Tenants.Where(t => t.Slug == DemoSeeder.DemoTenantSlug).Select(t => t.Id).SingleAsync(Ct);
    }

    [Fact]
    public async Task Reset_recreates_the_guide_starting_state_and_never_touches_the_demo_tenant()
    {
        var demoId = await DemoTenantIdAsync();
        var demoBefore = await RowsByTableAsync(demoId);

        var firstId = await ResetAsync();
        var admin = await factory.LoginAsync(DemoSeeder.GuideAdminEmail);
        await AssertStartingStateAsync(admin);

        // The guide at work: a category tree (self reference), a product, stock in (append-only journal), a role and a user.
        var parent = (await (await admin.PostAsJsonAsync("/api/catalog/categories", new { name = "Dentaire" }, Ct)).Content.ReadFromJsonAsync<Named>(Ct))!;
        (await admin.PostAsJsonAsync("/api/catalog/categories", new { name = "Anesthésie", parentId = parent.Id }, Ct)).EnsureSuccessStatusCode();
        (await admin.PostAsJsonAsync("/api/catalog/units", new { name = "Boîte", code = "BTE" }, Ct)).EnsureSuccessStatusCode();
        var created = await admin.PostAsJsonAsync("/api/catalog/products", await ProductTests.NewProductBody(admin, "GNT-NIT-M"), Ct);
        created.StatusCode.Should().Be(HttpStatusCode.OK, await created.Content.ReadAsStringAsync(Ct));
        var variant = (await created.Content.ReadFromJsonAsync<Product>(Ct))!.Variants.Single();
        var cas = (await admin.GetFromJsonAsync<List<Warehouse>>("/api/stock/warehouses", Ct))!.Single();
        var adjusted = await StockTests.AdjustAsync(admin, cas.Id, cas.Locations.Single(l => l.Code == "A-01").Id, variant.Id, 10, "GNT-2702", new DateOnly(2027, 2, 28));
        adjusted.Status.Should().Be("Validated");
        var driver = (await (await admin.PostAsJsonAsync("/api/roles", new { name = "Livreur", permissions = new[] { "Deliveries.Drive" } }, Ct)).Content.ReadFromJsonAsync<Role>(Ct))!;
        (await admin.PostAsJsonAsync("/api/users", new { email = "livreur@md-guide.test", fullName = "Livreur", password = DemoSeeder.DemoPassword, preferredLocale = "fr", roleIds = new[] { driver.Id } }, Ct))
            .EnsureSuccessStatusCode();
        (await RowsByTableAsync(firstId))["stock_movements"].Should().BeGreaterThan(0);

        // Second run: everything the guide did is gone, the starting state is back, under a new tenant row.
        var secondId = await ResetAsync();
        (await RowsByTableAsync(firstId)).Where(r => r.Value > 0).Should().BeEmpty("every table carrying the tenant id is purged");
        var after = await RowsByTableAsync(secondId);
        after["products"].Should().Be(0);
        after["stock_movements"].Should().Be(0);
        after["users"].Should().Be(1);
        await AssertStartingStateAsync(await factory.LoginAsync(DemoSeeder.GuideAdminEmail));
        var login = await factory.CreateClient().PostAsJsonAsync("/api/auth/login", new { email = "livreur@md-guide.test", password = DemoSeeder.DemoPassword }, Ct);
        login.IsSuccessStatusCode.Should().BeFalse("accounts created by the guide are removed");

        (await RowsByTableAsync(demoId)).Should().BeEquivalentTo(demoBefore, "the demo tenant is untouched");
        (await factory.LoginAsync()).Should().NotBeNull("the demo administrator still signs in");
    }

    [Fact]
    public async Task Purge_refuses_any_other_tenant()
    {
        var demoId = await DemoTenantIdAsync();
        using var scope = factory.OwnerServices.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(Ct);
        var bySlug = () => TenantPurge.PurgeAsync(db, demoId, DemoSeeder.DemoTenantSlug, Ct);
        await bySlug.Should().ThrowAsync<InvalidOperationException>();
        var mislabelled = () => TenantPurge.PurgeAsync(db, demoId, DemoSeeder.GuideTenantSlug, Ct);
        await mislabelled.Should().ThrowAsync<InvalidOperationException>("the slug is checked against the tenant row, not trusted");
    }

    private static async Task AssertStartingStateAsync(HttpClient admin)
    {
        var roles = (await admin.GetFromJsonAsync<List<Role>>("/api/roles", Ct))!.Select(r => r.Name).ToList();
        roles.Should().BeEquivalentTo(["Administrator", "Warehouse", "StockManager", "Sales", "Purchasing", "Cashier", "Accounting"]);
        var rates = (await admin.GetFromJsonAsync<List<TaxRate>>("/api/settings/tax-rates", Ct))!;
        rates.Select(r => r.Rate).Should().BeEquivalentTo([20m, 14m, 10m, 7m, 0m]);
        rates.Single(r => r.IsDefault).Rate.Should().Be(20m);
        (await admin.GetFromJsonAsync<List<Named>>("/api/settings/payment-terms", Ct))!.Should().NotBeEmpty();
        var warehouse = (await admin.GetFromJsonAsync<List<Warehouse>>("/api/stock/warehouses", Ct))!.Single();
        warehouse.Code.Should().Be("CAS");
        warehouse.Name.Should().Be("Dépôt Casablanca");
        warehouse.Locations.Select(l => l.Code).Should().BeEquivalentTo(["QUAI", "A-01", "A-02", "B-01", "QUAR"]);
        warehouse.Locations.Single(l => l.IsDefault).Code.Should().Be("A-01");
        warehouse.Locations.Single(l => l.Code == "QUAI").Kind.Should().Be("Receiving");
        warehouse.Locations.Single(l => l.Code == "QUAR").Kind.Should().Be("Quarantine");
        (await admin.GetFromJsonAsync<List<Register>>("/api/cash/registers", Ct))!.Select(r => r.Code).Should().Equal("CAISSE-1");
        (await admin.GetFromJsonAsync<SalesTests.Page<Named>>("/api/catalog/products", Ct))!.Items.Should().BeEmpty();
        (await admin.GetFromJsonAsync<SalesTests.Page<Named>>("/api/partners/customers", Ct))!.Items.Should().BeEmpty();
    }
}
