using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Tenancy;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Persistence.Seeding;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class FoundationTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void Every_endpoint_declares_a_permission_or_is_explicitly_anonymous()
    {
        var endpoints = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.StartsWith("/api", StringComparison.Ordinal) == true);

        var unprotected = endpoints.Where(e =>
                e.Metadata.GetMetadata<PermissionMetadata>() is null
                && e.Metadata.GetMetadata<IAllowAnonymous>() is null
                // Session endpoints only need an authenticated user (they act on the caller's own account).
                && !e.RoutePattern.RawText!.StartsWith("/api/auth", StringComparison.Ordinal))
            .Select(e => e.DisplayName).ToList();

        unprotected.Should().BeEmpty();
    }

    [Fact]
    public async Task A_tenant_never_sees_another_tenants_rows()
    {
        var admin = await factory.LoginAsync();
        (await admin.PostAsJsonAsync("/api/catalog/brands", new { name = "Marque isolée" }, Ct)).EnsureSuccessStatusCode();

        await CreateOtherTenantUserAsync("other@tenant.test");
        var other = await factory.LoginAsync("other@tenant.test");
        var page = await other.GetFromJsonAsync<Page>("/api/catalog/brands?q=isolée", Ct);
        page!.Total.Should().Be(0);

        var mine = await admin.GetFromJsonAsync<Page>("/api/catalog/brands?q=isolée", Ct);
        mine!.Total.Should().Be(1);
    }

    [Fact]
    public async Task Missing_permission_is_403()
    {
        var cashier = await factory.LoginAsync("caisse@demo.ma");
        var response = await cashier.PutAsJsonAsync("/api/settings/company", new { }, Ct);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Changes_are_written_to_the_audit_log()
    {
        var admin = await factory.LoginAsync();
        (await admin.PostAsJsonAsync("/api/catalog/units", new { name = "Boîte de 50", code = "BX50" }, Ct)).EnsureSuccessStatusCode();
        var logs = await admin.GetFromJsonAsync<Page>("/api/audit-logs?entityType=UnitOfMeasure", Ct);
        logs!.Total.Should().BeGreaterThan(0);
    }

    private async Task CreateOtherTenantUserAsync(string email)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenant = new Tenant("Other", "other-" + Guid.NewGuid().ToString("N")[..6]);
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync(Ct);
        using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(tenant.Id);
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = new User { TenantId = tenant.Id, Email = email, UserName = email, FullName = "Other" };
        (await users.CreateAsync(user, DemoSeeder.DemoPassword)).Succeeded.Should().BeTrue();
        var role = new Role { Name = "Administrator", NormalizedName = "ADMINISTRATOR", TenantId = tenant.Id, IsSystem = true };
        db.Roles.Add(role);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = role.Id });
        await db.SaveChangesAsync(Ct);
    }

    private sealed record Page(int Total);
}
