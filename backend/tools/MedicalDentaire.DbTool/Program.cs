using MedicalDentaire.Application;
using MedicalDentaire.Infrastructure;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Persistence.Seeding;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

// Database maintenance: `migrate` applies EF migrations, `seed` loads idempotent demo data, `reset-demo` wipes and
// recreates the demo guide tenant (slug "guide") without touching any other tenant.
// Reads the same configuration as the API (user-secrets in development, env vars in production).
var command = args.FirstOrDefault() ?? "migrate";
var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddUserSecrets("medicaldentaire-api");
// The DbTool works as the migration role (owner of the tables, BYPASSRLS, every statement it runs traced in the
// PostgreSQL log): ConnectionStrings:Migrations. The API never uses it; it connects as the application role, which
// row-level security confines to one tenant (D143).
var migrationConnection = builder.Configuration.GetConnectionString("Migrations");
if (string.IsNullOrWhiteSpace(migrationConnection))
{
    Console.Error.WriteLine("ConnectionStrings:Migrations is not configured (migration role; env ConnectionStrings__Migrations).");
    return 1;
}

builder.Configuration["ConnectionStrings:Default"] = MedicalDentaire.Infrastructure.DependencyInjection.WithApplicationName(migrationConnection, "medicaldentaire-dbtool");
builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<DemoSeeder>();

using var host = builder.Build();
using var scope = host.Services.CreateScope();
var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

switch (command)
{
    case "migrate":
        await db.Database.MigrateAsync();
        Console.WriteLine("Migrations applied.");
        break;
    case "seed":
        // Outside development the shared demo password is refused: every account needs its own (Seed__Passwords__<local part>).
        var missing = DemoSeeder.DemoUsers.Select(u => u.Email.Split('@')[0])
            .Where(local => string.IsNullOrEmpty(builder.Configuration[$"Seed:Passwords:{local}"])).ToList();
        // Weak test passwords and password resets are honoured only in the Recette environment (see DemoSeeder);
        // a Production seed always goes through the full password policy.
        if (builder.Environment.IsProduction() && builder.Configuration.GetValue("Seed:ResetPasswords", false))
        {
            Console.Error.WriteLine("Seed:ResetPasswords is refused in Production.");
            return 1;
        }

        if (!builder.Environment.IsDevelopment() && missing.Count > 0)
        {
            Console.Error.WriteLine($"Missing seed passwords for: {string.Join(", ", missing)}.");
            return 1;
        }

        await db.Database.MigrateAsync();
        var tenant = await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(CancellationToken.None);
        Console.WriteLine($"Demo data ready for tenant '{tenant.Slug}'.");
        break;
    case "reset-demo":
    {
        // Every account of the guide shares one password (Seed:Passwords:guide, env Seed__Passwords__guide); only a
        // developer machine may fall back to the demo password.
        var password = builder.Configuration["Seed:Passwords:guide"];
        if (string.IsNullOrEmpty(password))
        {
            if (!builder.Environment.IsDevelopment())
            {
                Console.Error.WriteLine("Missing the guide password (Seed:Passwords:guide).");
                return 1;
            }

            password = DemoSeeder.DemoPassword;
        }

        // No migration here: the schema is the one the running version deployed (deploy.sh migrates).
        var guide = await scope.ServiceProvider.GetRequiredService<DemoSeeder>().ResetGuideAsync(password, CancellationToken.None);
        Console.WriteLine($"Tenant '{guide.Slug}' reset to its starting state ({DemoSeeder.GuideAdminEmail}).");
        break;
    }

    default:
        Console.Error.WriteLine("Usage: dbtool migrate|seed|reset-demo");
        return 1;
}

return 0;
