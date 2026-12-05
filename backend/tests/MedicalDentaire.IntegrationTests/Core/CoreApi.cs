using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Tenancy;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Persistence.Seeding;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MedicalDentaire.IntegrationTests.Core;

/// <summary>
/// Core campaign (TEST-02) runs in its own schema: its journeys assert exact balances and sequences, which other
/// test classes writing to the same tenant at the same time would disturb.
/// </summary>
[CollectionDefinition(Name)]
public sealed class CoreCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "core";
}

/// <summary>Thin JSON client over the real HTTP API: every call asserts success and shows the error body when it fails.</summary>
internal sealed class Api(HttpClient client)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public HttpClient Client => client;

    public static async Task<JsonNode> Ok(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync(Ct);
        response.IsSuccessStatusCode.Should().BeTrue($"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri?.PathAndQuery} returned {(int)response.StatusCode}: {body}");
        return string.IsNullOrWhiteSpace(body) ? new JsonObject() : JsonNode.Parse(body)!;
    }

    public async Task<JsonNode> Get(string url) => await Ok(await client.GetAsync(url, Ct));

    public async Task<JsonNode> Post(string url, object? body = null) =>
        await Ok(body is null ? await client.PostAsync(url, null, Ct) : await client.PostAsJsonAsync(url, body, Ct));

    public async Task<JsonNode> Put(string url, object body) => await Ok(await client.PutAsJsonAsync(url, body, Ct));

    public Task<HttpResponseMessage> RawPost(string url, object? body = null) =>
        body is null ? client.PostAsync(url, null, Ct) : client.PostAsJsonAsync(url, body, Ct);

    // ---- Reference data ----

    public async Task<(Guid Id, Guid Shelf)> WarehouseAsync(string code, string location = "A-01")
    {
        var all = (await Get("/api/stock/warehouses")).AsArray();
        var w = all.Single(x => x!["code"]!.GetValue<string>() == code)!;
        var shelf = w["locations"]!.AsArray().Single(l => l!["code"]!.GetValue<string>() == location)!;
        return (G(w, "id"), G(shelf, "id"));
    }

    public async Task<decimal> DefaultTaxRateAsync() =>
        (await Get("/api/settings/tax-rates")).AsArray().First(t => t!["isDefault"]!.GetValue<bool>())!["rate"]!.GetValue<decimal>();

    public async Task<(Guid Variant, string Sku)> NewProductAsync(string prefix, bool serials = false)
    {
        var sku = prefix + "-" + Guid.NewGuid().ToString("N")[..6].ToUpperInvariant();
        await Ok(await client.PostAsJsonAsync("/api/catalog/products", await ProductTests.NewProductBody(client, sku, serials: serials), Ct));
        return ((await StockTests.VariantAsync(client, sku)).VariantId, sku);
    }

    public async Task<Guid> NewSupplierAsync(string name) => G(await Post("/api/partners/suppliers", new
    {
        name = name + " " + Guid.NewGuid().ToString("N")[..6], isActive = true, contacts = Array.Empty<object>(), addresses = Array.Empty<object>(),
    }), "id");

    public async Task<Guid> NewCustomerAsync(string name, string? ice = null) => G(await Post("/api/partners/customers", new
    {
        name = name + " " + Guid.NewGuid().ToString("N")[..6], type = "Clinic", isActive = true, creditLimit = 0m, ice,
        contacts = Array.Empty<object>(), addresses = Array.Empty<object>(),
    }), "id");

    /// <summary>Validated stock adjustment of one line (positive = entry, negative = exit).</summary>
    public async Task<JsonNode> AdjustAsync(Guid warehouseId, Guid locationId, Guid variantId, decimal quantity, string? lot, DateOnly? expiry, string[]? serials = null)
    {
        var draft = await Post("/api/stock/adjustments", new
        {
            warehouseId, date = Today, reason = "Stock initial (test)", status = "Draft",
            lines = new[] { new { variantId, locationId, lotNumber = lot, expiryDate = expiry, quantity, serials = serials ?? [] } },
        });
        return await Post($"/api/stock/adjustments/{G(draft, "id")}/validate");
    }

    // ---- Reads used by the journeys ----

    public sealed record Level(decimal OnHand, decimal Reserved, decimal Available, decimal AverageCost);

    public async Task<Level> LevelAsync(string sku)
    {
        var row = (await Get($"/api/stock/levels?q={sku}"))["items"]!.AsArray().SingleOrDefault(r => r!["sku"]!.GetValue<string>() == sku);
        return row is null ? new Level(0, 0, 0, 0) : new Level(D(row, "onHand"), D(row, "reserved"), D(row, "available"), D(row, "averageCost"));
    }

    public async Task<decimal> LotOnHandAsync(Guid variantId, string lot) =>
        (await Get($"/api/stock/levels/{variantId}")).AsArray().Where(d => d!["lotNumber"]?.GetValue<string>() == lot).Sum(d => D(d!, "onHand"));

    /// <summary>Balance shown in the partner list (customers: what they owe; suppliers: what we owe).</summary>
    public async Task<decimal> BalanceAsync(string kind, Guid partnerId)
    {
        var code = S(await Get($"/api/partners/{kind}/{partnerId}"), "code");
        return D((await Get($"/api/partners/{kind}?q={code}"))["items"]!.AsArray().Single(p => G(p!, "id") == partnerId)!, "balance");
    }

    /// <summary>Statement over all time: it must close on the partner's list balance.</summary>
    public async Task<JsonNode> StatementAsync(string kind, Guid partnerId)
    {
        var statement = await Get($"/api/partners/{kind}/{partnerId}/statement?from=2000-01-01&to={Today.AddYears(1):yyyy-MM-dd}");
        D(statement, "closingBalance").Should().Be(await BalanceAsync(kind, partnerId), $"the {kind} statement closes on the list balance");
        return statement;
    }

    public async Task<List<JsonNode>> HistoryAsync(string segment, Guid id) =>
        [.. (await Get($"/api/history/{segment}/{id}?pageSize=100"))["items"]!.AsArray().Select(e => e!)];

    /// <summary>Asserts the activity journal holds the status change of the record, by the demo administrator, with old → new values.</summary>
    public async Task AssertStatusLoggedAsync(string segment, Guid id, string from, string to, string user = "Administrateur Démo")
    {
        var history = await HistoryAsync(segment, id);
        history.Should().Contain(e => e["payload"] != null && e["payload"]!["fields"]!.AsArray().Any(f =>
                f!["name"]!.GetValue<string>() == "Status" && f["old"]!.GetValue<string>() == from && f["new"]!.GetValue<string>() == to)
            && e["userName"]!.GetValue<string>() == user,
            $"{segment}/{id} logs Status {from} → {to} by {user}; journal: {string.Join(" | ", history.Select(h => h.ToJsonString()))}");
    }

    public async Task<List<JsonNode>> MovementsAsync(string documentNumber) =>
        [.. (await Get($"/api/stock/movements?q={documentNumber}&pageSize=100"))["items"]!.AsArray().Select(m => m!).Where(m => m["sourceNumber"]?.GetValue<string>() == documentNumber)];

    // ---- JSON helpers ----

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    public static Guid G(JsonNode n, string p) => Guid.Parse(n[p]!.GetValue<string>());

    public static decimal D(JsonNode n, string p) => n[p] is { } v ? v.GetValue<decimal>() : 0m;

    public static string S(JsonNode n, string p) => n[p]!.GetValue<string>();

    public static List<JsonNode> Items(JsonNode n, string p = "lines") => [.. n[p]!.AsArray().Select(x => x!)];

    /// <summary>Legal number format: PREFIX-YYYY-NNNNN.</summary>
    public static int Seq(string number, string prefix)
    {
        number.Should().MatchRegex($@"^{prefix}-{Today.Year}-\d{{5}}$");
        return int.Parse(number[^5..], CultureInfo.InvariantCulture);
    }
}

/// <summary>Direct database access to the test schema (second tenant, raw SQL checks).</summary>
internal static class CoreDb
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>A second tenant with its own administrator (same approach as the journal isolation tests).</summary>
    public static async Task<string> CreateOtherTenantAdminAsync(ApiFactory factory)
    {
        var email = $"core-{Guid.NewGuid():N}@other.test";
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
        return email;
    }

    /// <summary>Runs raw SQL on the test schema outside the application, as the owner role (a DBA or a script):
    /// row-level security does not hide rows from it, so the immutability triggers are what must refuse.</summary>
    public static async Task<int> ExecAsync(ApiFactory factory, string sql, params object[] parameters)
    {
        await using var connection = new NpgsqlConnection(factory.OwnerConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < parameters.Length; i++) command.Parameters.AddWithValue("p" + i, parameters[i]);
        return await command.ExecuteNonQueryAsync(Ct);
    }

    public static async Task<T?> ScalarAsync<T>(ApiFactory factory, string sql, params object[] parameters)
    {
        await using var connection = new NpgsqlConnection(factory.OwnerConnectionString);
        await connection.OpenAsync(Ct);
        await using var command = new NpgsqlCommand(sql, connection);
        for (var i = 0; i < parameters.Length; i++) command.Parameters.AddWithValue("p" + i, parameters[i]);
        var value = await command.ExecuteScalarAsync(Ct);
        return value is null or DBNull ? default : (T)value;
    }

    public static async Task ExpectRefusedAsync(ApiFactory factory, string sql, params object[] parameters)
    {
        var run = () => ExecAsync(factory, sql, parameters);
        await run.Should().ThrowAsync<PostgresException>($"the database refuses: {sql}");
    }
}

internal static class StatusExtensions
{
    public static bool IsClientError(this HttpStatusCode code) => (int)code is >= 400 and < 500;
}
