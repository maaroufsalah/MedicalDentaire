using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Infrastructure.Identity;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Storage;
using MedicalDentaire.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace MedicalDentaire.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("ConnectionStrings:Default is not configured (use dotnet user-secrets or env ConnectionStrings__Default).");

        services.AddHttpContextAccessor();
        services.AddScoped<ITenantContext, HttpTenantContext>();
        services.AddScoped<ICurrentUser, HttpCurrentUser>();
        services.AddScoped<AuditCollector>();
        services.AddScoped<IAuditTrail>(sp => sp.GetRequiredService<AuditCollector>());

        services.AddDbContext<AppDbContext>(options => options
            .UseNpgsql(connectionString, npgsql => npgsql.MigrationsHistoryTable("__ef_migrations_history"))
            .UseSnakeCaseNamingConvention());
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
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<Application.Catalog.ILabelRenderer, Pdf.LabelRenderer>();
        services.AddSingleton<Application.Documents.IDocumentRenderer, Pdf.DocumentRenderer>();
        services.AddSingleton<Application.Catalog.IProductSpreadsheet, Excel.ProductSpreadsheet>();
        services.AddSingleton<Application.Partners.IStatementSpreadsheet, Excel.StatementSpreadsheet>();
        services.AddSingleton<Application.Accounting.IReportSpreadsheet, Excel.ReportSpreadsheet>();

        services.AddHealthChecks().AddNpgSql(connectionString, name: "postgres");
        return services;
    }
}
