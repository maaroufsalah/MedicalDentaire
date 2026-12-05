using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Infrastructure.Identity;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Storage;
using MedicalDentaire.Infrastructure.Tenancy;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.Infrastructure;

public static class DependencyInjection
{
    private static readonly TenantSessionInterceptor TenantInterceptor = new();
    private static readonly TenantSessionInterceptor.TransactionStart TenantTransactionInterceptor = new();

    /// <summary>Names the connections (pg_stat_activity, server log) unless the connection string already does.</summary>
    public static string WithApplicationName(string connectionString, string name)
    {
        var builder = new Npgsql.NpgsqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrEmpty(builder.ApplicationName)) builder.ApplicationName = name;
        return builder.ConnectionString;
    }

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = WithApplicationName(configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured (use dotnet user-secrets or env ConnectionStrings__Default)."),
            configuration["Database:ApplicationName"] ?? "medicaldentaire-api");

        services.AddHttpContextAccessor();
        services.AddScoped<ITenantContext, HttpTenantContext>();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddScoped<AuditCollector>();
        services.AddScoped<IAuditTrail>(sp => sp.GetRequiredService<AuditCollector>());

        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention()
            // Row-level security: the tenant of the scope goes to PostgreSQL with every transaction (D141).
            .AddInterceptors(TenantInterceptor, TenantTransactionInterceptor));
        services.AddScoped<ITenantDirectory, TenantDirectory>();
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<IUnitOfWork>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddScoped<INumberSequence, NumberSequence>();

        services.AddIdentityCore<User>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequireUppercase = true;
                options.Password.RequireDigit = true;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddRoles<Role>()
            .AddEntityFrameworkStores<AppDbContext>();

        services.AddSingleton<JwtTokenService>();
        services.AddScoped<AuthService>();
        // Storage:Provider picks the byte store; only « Local » exists today (an S3-compatible store plugs in here).
        var provider = configuration["Storage:Provider"] ?? "Local";
        if (!provider.Equals("Local", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException($"Unknown Storage:Provider '{provider}'.");
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddHostedService<Storage.StorageMaintenanceWorker>();
        services.AddSingleton<Application.Catalog.ILabelRenderer, Pdf.LabelRenderer>();
        services.AddSingleton<Application.Documents.IDocumentRenderer, Pdf.DocumentRenderer>();
        services.AddSingleton<Application.Catalog.IProductSpreadsheet, Excel.ProductSpreadsheet>();
        services.AddSingleton<Application.Partners.IStatementSpreadsheet, Excel.StatementSpreadsheet>();
        services.AddSingleton<Application.Accounting.IReportSpreadsheet, Excel.ReportSpreadsheet>();

        // Data Protection encrypts the stored SMTP password. Keys must survive restarts and redeployments: in production
        // DataProtection:KeysPath points at a mounted folder (see docs/DEPLOY.md); without it the default per-user folder is used.
        var dataProtection = services.AddDataProtection().SetApplicationName("MedicalDentaire");
        var keysPath = configuration["DataProtection:KeysPath"];
        if (!string.IsNullOrWhiteSpace(keysPath)) dataProtection.PersistKeysToFileSystem(new DirectoryInfo(keysPath));
        services.AddSingleton<Application.Mail.ISecretProtector, Mail.DataProtectionSecretProtector>();
        services.AddSingleton<Application.Mail.IEmailSender, Mail.SmtpEmailSender>();

        services.AddHealthChecks().AddNpgSql(connectionString, name: "postgres");
        return services;
    }

    /// <summary>Background workers of the API host (not of the DbTool): the outbound e-mail queue.</summary>
    public static IServiceCollection AddBackgroundWorkers(this IServiceCollection services)
    {
        services.AddHostedService<Mail.OutboundEmailWorker>();
        return services;
    }
}
