using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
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
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class FoundationTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Sign-in, plus the public homepage (read, public images, contact form: tenant found from the host name).</summary>
    private static readonly HashSet<string> AnonymousEndpoints =
    [
        "POST /api/auth/login", "POST /api/auth/refresh", "POST /api/auth/logout",
        "GET /api/public/site", "GET /api/public/files/{id:guid}", "POST /api/public/contact",
        // The signed token is the authorisation: tenant + file, 5 minutes (D125).
        "GET /api/files/signed/{token}",
    ];

    /// <summary>Endpoints acting on the caller's own session or on tenant-wide utilities: any signed-in user.</summary>
    private static readonly HashSet<string> AuthenticatedOnlyEndpoints =
        ["GET /api/auth/me", "PUT /api/auth/me/preferences", "GET /api/search", "POST /api/files", "GET /api/files/{id:guid}", "GET /api/files/{id:guid}/link"];

    /// <summary>
    /// Writes mapped with a view permission on purpose: the handler requires the finer right (D49: collect or
    /// disburse, by payment direction), or the call only renders a printout.
    /// </summary>
    private static readonly HashSet<string> WritesWithViewPermission =
    [
        "POST /api/payments/{id:guid}/cancel", "POST /api/payments/{id:guid}/allocate",
        "POST /api/stock/warehouses/{id:guid}/location-labels",
        // Journal exports: POST only to carry the rows rendered on screen; nothing is written.
        "POST /api/audit-logs/xlsx", "POST /api/stock/movements/xlsx",
    ];

    private IReadOnlyList<(string Route, RouteEndpoint Endpoint)> ApiEndpoints() =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.StartsWith("/api", StringComparison.Ordinal) == true)
            .SelectMany(e => (e.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["ANY"])
                .Select(m => ($"{m} {e.RoutePattern.RawText!.TrimEnd('/')}", e)))
            .ToList();

    [Fact]
    public void Every_endpoint_declares_a_permission_or_is_explicitly_anonymous()
    {
        var endpoints = ApiEndpoints();
        endpoints.Should().NotBeEmpty();

        var unprotected = endpoints.Where(x =>
                x.Endpoint.Metadata.GetMetadata<PermissionMetadata>() is null
                && x.Endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null
                && !AuthenticatedOnlyEndpoints.Contains(x.Route))
            .Select(x => x.Route).ToList();
        unprotected.Should().BeEmpty("every endpoint needs .RequirePermission(...) or an explicit allow-list entry");

        var anonymous = endpoints.Where(x => x.Endpoint.Metadata.GetMetadata<IAllowAnonymous>() is not null).Select(x => x.Route).ToList();
        anonymous.Should().BeSubsetOf(AnonymousEndpoints, "only sign-in and public site endpoints may be anonymous");

        var authenticatedOnly = endpoints.Where(x => x.Endpoint.Metadata.GetOrderedMetadata<PermissionMetadata>().Any(p => p.Permission == "Authenticated"))
            .Select(x => x.Route).ToList();
        authenticatedOnly.Should().BeSubsetOf(AuthenticatedOnlyEndpoints);
    }

    [Fact]
    public void Writes_require_more_than_a_view_permission()
    {
        var weak = ApiEndpoints()
            .Where(x => !x.Route.StartsWith("GET ", StringComparison.Ordinal) && !WritesWithViewPermission.Contains(x.Route))
            .Where(x => x.Endpoint.Metadata.GetOrderedMetadata<PermissionMetadata>() is { Count: > 0 } permissions
                && permissions.All(p => p.Permission.EndsWith(".View", StringComparison.Ordinal)))
            .Select(x => x.Route).ToList();

        weak.Should().BeEmpty("a write mapped with *.View only must check a finer permission in its handler and be listed in WritesWithViewPermission");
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
    public async Task Validation_errors_carry_stable_codes_and_params_per_field()
    {
        var client = await factory.LoginAsync();
        var response = await client.PostAsJsonAsync("/api/partners/customers", new
        {
            name = new string('x', 201), ice = "123", type = "Clinic", isActive = true, creditLimit = -1m,
            contacts = Array.Empty<object>(), addresses = Array.Empty<object>(),
        }, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = (await response.Content.ReadFromJsonAsync<JsonObject>(Ct))!;
        body["code"]!.GetValue<string>().Should().Be("VALIDATION_FAILED");
        var codes = body["errorCodes"]!.AsObject();
        codes["partner.name"]![0]!["code"]!.GetValue<string>().Should().Be("MAX_LENGTH");
        codes["partner.name"]![0]!["params"]!["max"]!.GetValue<int>().Should().Be(200);
        codes["partner.ice"]![0]!["code"]!.GetValue<string>().Should().Be("ICE_FORMAT");
        codes["partner.creditLimit"]![0]!["code"]!.GetValue<string>().Should().Be("MUST_BE_AT_LEAST");
        codes["partner.creditLimit"]![0]!["params"]!["value"]!.GetValue<decimal>().Should().Be(0);
        body["errors"]!["partner.name"].Should().NotBeNull("the English messages stay for API clients");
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

    [Fact]
    public async Task On_a_tenant_domain_only_that_tenants_accounts_sign_in()
    {
        // The demo tenant owns a public domain; another tenant (an internal test tenant) has none.
        var host = "shop-" + Guid.NewGuid().ToString("N")[..6] + ".test";
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var demo = await db.Tenants.Where(t => t.Slug == DemoSeeder.DemoTenantSlug).Select(t => t.Id).SingleAsync(Ct);
            using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(demo);
            db.TenantDomains.Add(new TenantDomain { TenantId = demo, Host = host });
            await db.SaveChangesAsync(Ct);
        }
        var otherEmail = $"other-{Guid.NewGuid():N}@example.test";
        await CreateOtherTenantUserAsync(otherEmail);

        async Task<HttpStatusCode> SignIn(string email, string? forwardedHost)
        {
            var client = factory.CreateClient();
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login") { Content = JsonContent.Create(new { email, password = DemoSeeder.DemoPassword }) };
            if (forwardedHost is not null) request.Headers.Add("X-Forwarded-Host", forwardedHost);
            return (await client.SendAsync(request, Ct)).StatusCode;
        }

        (await SignIn(otherEmail, host)).Should().NotBe(HttpStatusCode.OK, "an internal tenant must not sign in on another tenant's domain");
        (await SignIn(otherEmail, "www." + host)).Should().NotBe(HttpStatusCode.OK);
        (await SignIn("admin@demo.ma", host)).Should().Be(HttpStatusCode.OK);
        (await SignIn(otherEmail, "localhost:14133")).Should().Be(HttpStatusCode.OK, "internal access (no tenant domain) stays open");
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
