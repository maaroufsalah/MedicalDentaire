using System.Net.Http.Json;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Persistence.Seeding;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace MedicalDentaire.IntegrationTests.Infrastructure;

/// <summary>
/// Runs the real API against a throwaway schema of the dev database (no Docker on the dev
/// machine): the schema is created, migrated and seeded once per test run, then dropped.
/// Connection string: user-secrets of the API, or env MD_IT_DATABASE.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _schema = "it_" + Guid.NewGuid().ToString("N")[..12];
    private readonly string _baseConnection;

    public ApiFactory()
    {
        var configuration = new ConfigurationBuilder().AddUserSecrets("medicaldentaire-api").AddEnvironmentVariables().Build();
        _baseConnection = configuration["MD_IT_DATABASE"] ?? configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("No database configured for integration tests.");
        ConnectionString = new NpgsqlConnectionStringBuilder(_baseConnection) { SearchPath = _schema }.ConnectionString;
    }

    public string ConnectionString { get; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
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
            await using var create = new NpgsqlCommand($"CREATE SCHEMA \"{_schema}\"", connection);
            await create.ExecuteNonQueryAsync();
        }

        using var scope = Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(CancellationToken.None);
    }

    public new async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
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
