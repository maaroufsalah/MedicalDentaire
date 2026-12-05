using MedicalDentaire.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Api.Hosting;

/// <summary>
/// Refuses to start the API on a database role that would ignore row-level security (superuser or BYPASSRLS, i.e. the
/// migration role): the tenant isolation would silently fall back to the EF query filters alone (D143). The
/// migration role belongs to the DbTool. <c>Database:AllowPrivilegedRole=true</c> is an explicit, logged escape hatch
/// for a one-off diagnosis, never a setting to keep.
/// </summary>
internal sealed class DatabaseRoleGuard(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<DatabaseRoleGuard> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var role = (await db.Database
            .SqlQuery<string>($"SELECT current_user::text || CASE WHEN rolsuper OR rolbypassrls THEN ':privileged' ELSE '' END AS \"Value\" FROM pg_roles WHERE rolname = current_user")
            .ToListAsync(cancellationToken)).Single();
        if (!role.EndsWith(":privileged", StringComparison.Ordinal)) return;

        if (configuration.GetValue("Database:AllowPrivilegedRole", false))
        {
            logger.LogCritical("SECURITY the API runs as {Role}, which bypasses row-level security (Database:AllowPrivilegedRole=true)", role);
            return;
        }

        throw new InvalidOperationException(
            $"The API connects as {role.Split(':')[0]}, a role that bypasses row-level security. Use the application role (medicaldentaire_<env>_app, see docs/DEPLOY.md).");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
