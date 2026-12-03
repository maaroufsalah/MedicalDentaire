using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Persistence.Seeding;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class DashboardTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    internal sealed record Comparison(decimal Current, decimal Previous);
    internal sealed record Daily(DateOnly Date, decimal Amount);
    internal sealed record Top(Guid VariantId, decimal Quantity, decimal Revenue);
    internal sealed record SalesSection(Comparison Today, Comparison Month, Comparison Year, List<Daily> Daily, List<Top> TopProducts);
    internal sealed record StockSection(int OutOfStock, int LowStock, decimal? StockValue);
    internal sealed record Dashboard(DateOnly Today, SalesSection? Sales, object? Margin, StockSection? Stock, object? Finance, object? Purchasing, object? Cash);
    internal sealed record Page<T>(List<T> Items);
    internal sealed record Customer(Guid Id);
    internal sealed record DocLine(Guid Id);
    internal sealed record Doc(Guid Id, string Status, decimal TotalHt, List<DocLine>? Lines = null);

    [Fact]
    public async Task Issued_invoice_is_counted_in_todays_revenue_and_stock_is_valued()
    {
        var client = await factory.LoginAsync();
        var before = await client.GetFromJsonAsync<Dashboard>("/api/dashboard", Ct);
        before!.Sales.Should().NotBeNull();
        before.Margin.Should().NotBeNull();

        var customer = (await client.GetFromJsonAsync<Page<Customer>>("/api/partners/customers", Ct))!.Items[0];
        var variant = await StockTests.VariantAsync(client, "MED-GNT-M");
        var draft = await client.PostAsJsonAsync("/api/sales/invoices", new
        {
            customerId = customer.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { variantId = variant.VariantId, quantity = 2m, unitPriceHt = 150m, discountPercent = 0m } },
        }, Ct);
        draft.IsSuccessStatusCode.Should().BeTrue(await draft.Content.ReadAsStringAsync(Ct));
        var invoice = await draft.Content.ReadFromJsonAsync<Doc>(Ct);
        var issued = await (await client.PostAsync($"/api/sales/invoices/{invoice!.Id}/issue", null, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        issued!.TotalHt.Should().Be(300m);

        var after = await client.GetFromJsonAsync<Dashboard>("/api/dashboard", Ct);
        after!.Sales!.Today.Current.Should().Be(before.Sales!.Today.Current + 300m);
        after.Sales.Month.Current.Should().Be(before.Sales.Month.Current + 300m);
        after.Sales.Daily.Should().HaveCount(30);
        after.Sales.Daily[^1].Date.Should().Be(after.Today);
        after.Sales.Daily[^1].Amount.Should().Be(after.Sales.Today.Current);
        after.Stock!.StockValue.Should().BeGreaterThan(0);
        after.Finance.Should().NotBeNull();
        after.Purchasing.Should().NotBeNull();
        after.Cash.Should().NotBeNull();
    }

    [Fact]
    public async Task Top_products_are_net_of_the_months_credit_notes()
    {
        var client = await factory.LoginAsync();
        // A customer of its own without credit limit: these large amounts must not weigh on the shared demo customers.
        var customer = (await (await client.PostAsJsonAsync("/api/partners/customers", new
        {
            name = "Clinique Top " + Guid.NewGuid().ToString("N")[..6], type = "Clinic", isActive = true, creditLimit = 0m,
            contacts = Array.Empty<object>(), addresses = Array.Empty<object>(),
        }, Ct)).Content.ReadFromJsonAsync<Customer>(Ct))!;
        var variant = await PurchasingTests.NewProductAsync(client, "TST-TOP-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant());
        var invoice = await (await client.PostAsJsonAsync("/api/sales/invoices", new
        {
            customerId = customer.Id, documentDate = DateOnly.FromDateTime(DateTime.UtcNow),
            lines = new[] { new { variantId = variant, quantity = 3m, unitPriceHt = 1_000_000m, discountPercent = 0m } },
        }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        var issued = await client.PostAsync($"/api/sales/invoices/{invoice!.Id}/issue", null, Ct);
        issued.IsSuccessStatusCode.Should().BeTrue(await issued.Content.ReadAsStringAsync(Ct));
        var credit = await (await client.PostAsJsonAsync("/api/sales/credit-notes", new
        {
            invoiceId = invoice.Id, reason = "Retour", restock = false, lines = new[] { new { invoiceLineId = invoice.Lines![0].Id, quantity = 1m } },
        }, Ct)).Content.ReadFromJsonAsync<Doc>(Ct);
        (await client.PostAsync($"/api/sales/credit-notes/{credit!.Id}/issue", null, Ct)).EnsureSuccessStatusCode();

        // 3 sold − 1 credited: the top shows what the month revenue counts, not the gross invoiced amount.
        var top = (await client.GetFromJsonAsync<Dashboard>("/api/dashboard", Ct))!.Sales!.TopProducts.Single(t => t.VariantId == variant);
        top.Quantity.Should().Be(2m);
        top.Revenue.Should().Be(2_000_000m);
    }

    [Fact]
    public async Task Sections_follow_the_users_view_permissions()
    {
        const string email = "dashboard-sales@demo.ma";
        await CreateUserAsync(email, [Permissions.Dashboard.View, Permissions.Sales.View]);
        var client = await factory.LoginAsync(email);

        var dashboard = await client.GetFromJsonAsync<Dashboard>("/api/dashboard", Ct);
        dashboard!.Sales.Should().NotBeNull();
        dashboard.Stock.Should().BeNull();
        dashboard.Margin.Should().BeNull(); // margin reveals costs: needs the valuation right as well
        dashboard.Finance.Should().BeNull();
        dashboard.Purchasing.Should().BeNull();
        dashboard.Cash.Should().BeNull();
    }

    [Fact]
    public async Task Dashboard_requires_its_permission()
    {
        const string email = "dashboard-none@demo.ma";
        await CreateUserAsync(email, [Permissions.Sales.View]);
        var client = await factory.LoginAsync(email);
        (await client.GetAsync("/api/dashboard", Ct)).StatusCode.Should().Be(System.Net.HttpStatusCode.Forbidden);
    }

    /// <summary>User of the demo tenant with a dedicated role holding exactly <paramref name="permissions"/>.</summary>
    private async Task CreateUserAsync(string email, string[] permissions)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenantId = await db.Users.IgnoreQueryFilters([AppDbContext.TenantFilter]).Where(u => u.NormalizedEmail == "ADMIN@DEMO.MA").Select(u => u.TenantId).FirstAsync(Ct);
        using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(tenantId);
        if (await db.Users.AnyAsync(u => u.NormalizedEmail == email.ToUpperInvariant(), Ct)) return;

        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = new User { TenantId = tenantId, Email = email, UserName = email, FullName = email };
        (await users.CreateAsync(user, DemoSeeder.DemoPassword)).Succeeded.Should().BeTrue();
        var name = "Test-" + email;
        var role = new Role { Name = name, NormalizedName = name.ToUpperInvariant(), TenantId = tenantId };
        foreach (var p in permissions) role.Permissions.Add(new RolePermission { RoleId = role.Id, Permission = p, TenantId = tenantId });
        db.Roles.Add(role);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = role.Id });
        await db.SaveChangesAsync(Ct);
    }
}
