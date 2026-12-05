using System.Globalization;
using System.Net.Http.Json;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MedicalDentaire.Application;
using MedicalDentaire.Infrastructure;
using Npgsql;

namespace MedicalDentaire.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the real API against a throwaway schema of the dedicated test database (no Docker on the dev
/// machine): the schema is created, migrated and seeded once per factory, then dropped. That schema is the
/// per-run reset: every run starts from an empty, freshly seeded schema.
/// Connection strings (environment, or user-secrets of the API): <c>MD_IT_DATABASE</c>, the migration role (owner of the
/// database, BYPASSRLS) that creates, migrates, grants, seeds and drops the schema, and <c>MD_IT_APP_DATABASE</c>, the
/// application role (no BYPASSRLS) the API under test connects with, exactly as in production: row-level security
/// is exercised by every test. <see cref="OwnerServices"/> / <see cref="OwnerConnectionString"/> give tests the
/// migration role for what only the DbTool does (guide reset) or to inspect rows across tenants.
/// The API's own <c>ConnectionStrings:Default</c> is deliberately not a fallback, so the tests can never land on the dev database.
/// Safety: the factory refuses any database whose name does not end with <c>_test</c> (never <c>_dev</c> or
/// <c>_recette</c>), since it creates and drops schemas there. At start it also drops the <c>it_*</c> schemas that
/// interrupted runs left behind: timestamped ones once older than <see cref="LeftoverAge"/>, legacy ones (no
/// timestamp) only when no other session is connected to the database, so a run in progress elsewhere is never broken.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string SchemaPrefix = "it_";
    private const string StampFormat = "yyyyMMddHHmmss";
    private static readonly TimeSpan LeftoverAge = TimeSpan.FromHours(6);
    private readonly string _schema = $"{SchemaPrefix}{DateTime.UtcNow.ToString(StampFormat, CultureInfo.InvariantCulture)}_{Guid.NewGuid().ToString("N")[..8]}";
    private readonly string _baseConnection;
    private readonly string _appRole;
    private IHost? _ownerHost;

    public ApiFactory()
    {
        var configuration = new ConfigurationBuilder().AddUserSecrets("medicaldentaire-api").AddEnvironmentVariables().Build();
        _baseConnection = configuration["MD_IT_DATABASE"]
            ?? throw new InvalidOperationException("No test database configured: set MD_IT_DATABASE (user-secrets or environment).");
        var appConnection = configuration["MD_IT_APP_DATABASE"]
            ?? throw new InvalidOperationException("No application role configured: set MD_IT_APP_DATABASE (role medicaldentaire_test_app, see docs/DEPLOY.md).");
        EnsureTestDatabase(_baseConnection);
        EnsureTestDatabase(appConnection);
        _appRole = new NpgsqlConnectionStringBuilder(appConnection).Username
            ?? throw new InvalidOperationException("MD_IT_APP_DATABASE has no user name.");
        OwnerConnectionString = new NpgsqlConnectionStringBuilder(_baseConnection) { SearchPath = _schema, ApplicationName = "medicaldentaire-it-owner" }.ConnectionString;
        ConnectionString = new NpgsqlConnectionStringBuilder(appConnection) { SearchPath = _schema }.ConnectionString;
    }

    /// <summary>Refuses to run against anything but a database named <c>*_test</c>.</summary>
    public static void EnsureTestDatabase(string connectionString)
    {
        var database = new NpgsqlConnectionStringBuilder(connectionString).Database;
        if (string.IsNullOrWhiteSpace(database) || !database.EndsWith("_test", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Integration tests only run against a dedicated database whose name ends with '_test' (got '{database}').");
        }
    }

    /// <summary>
    /// Whether a schema left by an earlier run may be dropped: timestamped names once older than <see cref="LeftoverAge"/>;
    /// names without a timestamp (<paramref name="legacy"/>) always qualify, the caller adds the "nobody else connected" check.
    /// </summary>
    public static bool IsLeftoverSchema(string name, DateTime utcNow, out bool legacy)
    {
        legacy = false;
        if (!name.StartsWith(SchemaPrefix, StringComparison.Ordinal)) return false;
        var stamp = name.Length >= SchemaPrefix.Length + StampFormat.Length ? name.Substring(SchemaPrefix.Length, StampFormat.Length) : "";
        if (DateTime.TryParseExact(stamp, StampFormat, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var created))
        {
            return utcNow - created > LeftoverAge;
        }

        legacy = true;
        return true;
    }

    private static async Task DropLeftoverSchemasAsync(NpgsqlConnection connection)
    {
        var names = new List<string>();
        await using (var list = new NpgsqlCommand(@"SELECT nspname FROM pg_namespace WHERE nspname LIKE 'it\_%'", connection))
        await using (var reader = await list.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync()) names.Add(reader.GetString(0));
        }

        await using var others = new NpgsqlCommand("SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND pid <> pg_backend_pid()", connection);
        var alone = Convert.ToInt64(await others.ExecuteScalarAsync(), CultureInfo.InvariantCulture) == 0;
        foreach (var name in names)
        {
            if (!IsLeftoverSchema(name, DateTime.UtcNow, out var legacy) || (legacy && !alone)) continue;
            await using var drop = new NpgsqlCommand($"DROP SCHEMA IF EXISTS \"{name}\" CASCADE", connection);
            await drop.ExecuteNonQueryAsync();
        }
    }

    /// <summary>Application role (row-level security applies), the API's connection.</summary>
    public string ConnectionString { get; }

    /// <summary>Migration role on the test schema (bypasses row-level security).</summary>
    public string OwnerConnectionString { get; }

    /// <summary>
    /// The application's services on the migration role, like the DbTool: for what only the DbTool does (guide reset,
    /// purge) and for checks across tenants. No HTTP pipeline, no background worker.
    /// </summary>
    public IServiceProvider OwnerServices => (_ownerHost ?? throw new InvalidOperationException("The factory is not initialised.")).Services;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Serilog:PreserveStaticLogger", "true");
        builder.UseSetting("ConnectionStrings:Default", ConnectionString);
        builder.UseSetting("Jwt:Secret", "integration-tests-secret-that-is-long-enough-0123456789");
        builder.UseSetting("Storage:Root", Path.Combine(Path.GetTempPath(), _schema));
        builder.UseSetting("RateLimit:AuthPerMinute", "10000");
        builder.UseSetting("RateLimit:ContactPer10Minutes", "10000");
        builder.UseSetting("Mail:PollSeconds", "1");
        builder.UseSetting("Storage:Maintenance", "false");
        builder.ConfigureServices(services =>
        {
            services.AddScoped<DemoSeeder>();
            // No network: e-mails are captured in memory.
            services.AddSingleton<FakeEmailSender>();
            services.AddSingleton<MedicalDentaire.Application.Mail.IEmailSender>(sp => sp.GetRequiredService<FakeEmailSender>());
        });
    }

    public async ValueTask InitializeAsync()
    {
        await using (var connection = new NpgsqlConnection(_baseConnection))
        {
            await connection.OpenAsync();
            await DropLeftoverSchemasAsync(connection);
            await using var create = new NpgsqlCommand($"CREATE SCHEMA \"{_schema}\"", connection);
            await create.ExecuteNonQueryAsync();
        }

        // As in a deployment: the migration role migrates and seeds (DbTool), then the API starts on the application role.
        _ownerHost = BuildServicesHost(OwnerConnectionString);
        using (var scope = _ownerHost.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
            await GrantApplicationRoleAsync();
            await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(CancellationToken.None);
        }

        _ = Services; // starts the API (role guard, workers) once the schema is ready
    }

    /// <summary>The application's services (no HTTP pipeline, workers not started) on the given connection, like the DbTool.</summary>
    public IHost BuildServicesHost(string connectionString)
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { EnvironmentName = "Development", DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["ConnectionStrings:Default"] = connectionString,
            ["Jwt:Secret"] = "integration-tests-secret-that-is-long-enough-0123456789",
            ["Storage:Root"] = Path.Combine(Path.GetTempPath(), _schema),
        });
        builder.Services.AddLogging();
        builder.Services.AddApplication();
        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.AddScoped<DemoSeeder>();
        return builder.Build();
    }

    /// <summary>
    /// What deploy/db/provision-app-role.sql grants on the public schema, for this test schema: data rights only, no
    /// DDL, no access to the migration history.
    /// </summary>
    private async Task GrantApplicationRoleAsync()
    {
        await using var connection = new NpgsqlConnection(OwnerConnectionString);
        await connection.OpenAsync();
        var schema = $"\"{_schema}\"";
        var role = "\"" + _appRole.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        await using var grant = new NpgsqlCommand($"""
            GRANT USAGE ON SCHEMA {schema} TO {role};
            GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA {schema} TO {role};
            GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA {schema} TO {role};
            GRANT EXECUTE ON ALL FUNCTIONS IN SCHEMA {schema} TO {role};
            REVOKE ALL ON TABLE {schema}.__ef_migrations_history FROM {role};
            """, connection);
        await grant.ExecuteNonQueryAsync();
    }

    public new async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        _ownerHost?.Dispose();
        NpgsqlConnection.ClearAllPools();
        await using var connection = new NpgsqlConnection(_baseConnection);
        await connection.OpenAsync();
        await using var drop = new NpgsqlCommand($"DROP SCHEMA IF EXISTS \"{_schema}\" CASCADE", connection);
        await drop.ExecuteNonQueryAsync();
    }

    /// <summary>HttpClient that keeps cookies, logged in as one of the seeded demo users.</summary>
    public async Task<HttpClient> LoginAsync(string email = "admin@demo.ma")
    {
        var client = CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true, BaseAddress = new Uri("http://localhost") });
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = DemoSeeder.DemoPassword });
        response.EnsureSuccessStatusCode();
        return client;
    }
}

[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
