using System.Net;
using System.Net.Http.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using MedicalDentaire.Api.Hosting;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Tenancy;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Persistence.Seeding;
using MedicalDentaire.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

namespace MedicalDentaire.IntegrationTests;

/// <summary>
/// Database-level tenant isolation (D141-D144): row-level security policies, the application role, the transaction-local
/// tenant on pooled connections, composite tenant keys and the token ↔ domain tenant check.
/// </summary>
[Collection(ApiCollection.Name)]
public sealed class RowLevelSecurityTests(ApiFactory factory)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    /// <summary>Unique indexes deliberately global (D142): login e-mail, a host name, a physical storage key.</summary>
    private static readonly string[] GlobalUniqueIndexes = ["users.UserNameIndex", "tenant_domains.ix_tenant_domains_host", "file_objects.ix_file_objects_storage_key"];

    [Fact]
    public async Task Every_tenant_table_has_forced_row_level_security_and_the_policy()
    {
        await using var connection = await OpenAsync(factory.OwnerConnectionString);
        var unprotected = await ListAsync(connection, """
            SELECT c.relname::text FROM pg_class c
              JOIN pg_namespace n ON n.oid = c.relnamespace
              JOIN pg_attribute a ON a.attrelid = c.oid AND a.attname = 'tenant_id' AND NOT a.attisdropped
             WHERE n.nspname = current_schema() AND c.relkind IN ('r', 'p')
               AND NOT (c.relrowsecurity AND c.relforcerowsecurity
                        AND EXISTS (SELECT 1 FROM pg_policies p WHERE p.schemaname = n.nspname AND p.tablename = c.relname
                                       AND p.policyname = 'tenant_isolation' AND p.cmd = 'ALL'
                                       AND p.qual LIKE '%app.tenant_id%' AND p.with_check LIKE '%app.tenant_id%'))
            """);
        unprotected.Should().BeEmpty("a migration adding a tenant table must run TenantRlsSql.ApplyPolicies");
        (await ScalarAsync<long>(connection, "SELECT count(*) FROM pg_policies WHERE schemaname = current_schema() AND policyname = 'tenant_isolation'"))
            .Should().BeGreaterThan(80);
    }

    [Fact]
    public async Task The_application_role_cannot_bypass_row_level_security_nor_change_the_schema()
    {
        await using var connection = await OpenAsync(factory.ConnectionString);
        (await ScalarAsync<bool>(connection, "SELECT rolsuper OR rolbypassrls OR rolcreatedb OR rolcreaterole FROM pg_roles WHERE rolname = current_user"))
            .Should().BeFalse();
        (await ScalarAsync<bool>(connection, "SELECT has_schema_privilege(current_user, current_schema(), 'CREATE')")).Should().BeFalse();
        (await ScalarAsync<bool>(connection, "SELECT bool_or(pg_has_role(current_user, c.relowner, 'USAGE')) FROM pg_class c WHERE c.relnamespace = current_schema()::regnamespace"))
            .Should().BeFalse("the application role owns no table (owners are not subject to non-forced policies and may alter them)");
        var drop = () => ExecuteAsync(connection, "DROP POLICY tenant_isolation ON products");
        await drop.Should().ThrowAsync<PostgresException>();
    }

    [Fact]
    public async Task Lookup_functions_are_security_definer_with_a_pinned_search_path_and_not_public()
    {
        await using var connection = await OpenAsync(factory.OwnerConnectionString);
        var functions = await ListAsync(connection, """
            SELECT p.proname || '|' || p.prosecdef || '|' || coalesce(array_to_string(p.proconfig, ','), '') || '|'
                   || has_function_privilege('public', p.oid, 'EXECUTE')
              FROM pg_proc p WHERE p.pronamespace = current_schema()::regnamespace AND p.proname LIKE 'md\_%'
             ORDER BY 1
            """);
        functions.Should().HaveCount(5);
        functions.Should().OnlyContain(f => f.Contains("|true|search_path=", StringComparison.Ordinal) && f.EndsWith("|false", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Without_a_tenant_nothing_is_visible_and_nothing_can_be_inserted()
    {
        var demo = await DemoTenantAsync();
        await using var connection = await OpenAsync(factory.ConnectionString);
        (await ScalarAsync<long>(connection, "SELECT count(*) FROM products")).Should().Be(0);
        (await ScalarAsync<long>(connection, "SELECT count(*) FROM users")).Should().Be(0);
        var insert = () => ExecuteAsync(connection, $"INSERT INTO units (id, tenant_id, code, name, created_at, is_deleted) VALUES ('{Guid.CreateVersion7()}', '{demo}', 'X', 'X', now(), false)");
        (await insert.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("42501", "the policy's WITH CHECK refuses a row of no tenant in scope");

        await using var transaction = await connection.BeginTransactionAsync(Ct);
        await ExecuteAsync(connection, $"SELECT set_config('app.tenant_id', '{demo}', true)");
        (await ScalarAsync<long>(connection, "SELECT count(*) FROM products")).Should().BeGreaterThan(0);
        var other = Guid.CreateVersion7();
        var foreign = () => ExecuteAsync(connection, $"UPDATE products SET tenant_id = '{other}'");
        (await foreign.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("42501", "a row cannot be moved to another tenant");
    }

    [Fact]
    public async Task A_pooled_connection_never_carries_a_tenant_to_its_next_user()
    {
        var demo = await DemoTenantAsync();
        var other = await CreateTenantAsync();
        // One physical connection for the whole test: every scope below reuses it from the pool. NoResetOnClose: Npgsql's
        // own DISCARD ALL on return to the pool is switched off, so only the transaction-local setting protects.
        var single = new NpgsqlConnectionStringBuilder(factory.ConnectionString) { MaxPoolSize = 1, NoResetOnClose = true, ApplicationName = "it-pool-" + Guid.NewGuid().ToString("N")[..8] }.ConnectionString;
        using var host = factory.BuildServicesHost(single);
        var pids = new HashSet<int>();

        async Task<(long Products, string? Leftover)> ReadAsync(Guid? tenant)
        {
            using var scope = host.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            using var entered = tenant is { } t ? scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(t) : null;
            var products = await db.Products.IgnoreQueryFilters().LongCountAsync(Ct);
            // Raw ADO on the same pooled connection, outside the interceptor: what the session itself carries.
            var connection = db.Database.GetDbConnection();
            await connection.OpenAsync(Ct);
            try
            {
                await using var command = connection.CreateCommand();
                command.CommandText = "SELECT pg_backend_pid(), current_setting('app.tenant_id', true)";
                await using var reader = await command.ExecuteReaderAsync(Ct);
                await reader.ReadAsync(Ct);
                pids.Add(reader.GetInt32(0));
                return (products, reader.IsDBNull(1) ? null : reader.GetString(1));
            }
            finally
            {
                await connection.CloseAsync();
            }
        }

        var first = await ReadAsync(demo);
        first.Products.Should().BeGreaterThan(0);
        first.Leftover.Should().BeNullOrEmpty("the tenant is transaction-local: nothing stays on the session");
        (await ReadAsync(other)).Products.Should().Be(0, "the other tenant never sees the demo tenant's rows on the reused connection");
        (await ReadAsync(null)).Products.Should().Be(0);

        // Exception in the middle of a transaction: rolled back, the next user starts clean.
        using (var scope = host.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(demo);
            await using var transaction = await db.Database.BeginTransactionAsync(Ct);
            (await db.Products.LongCountAsync(Ct)).Should().BeGreaterThan(0);
            var failing = () => db.Database.ExecuteSqlRawAsync("SELECT 1 / 0", Ct);
            await failing.Should().ThrowAsync<PostgresException>();
        }

        var after = await ReadAsync(null);
        after.Products.Should().Be(0);
        after.Leftover.Should().BeNullOrEmpty();
        (await ReadAsync(other)).Products.Should().Be(0);
        (await ReadAsync(demo)).Products.Should().Be(first.Products, "the right tenant still sees its rows");
        pids.Should().ContainSingle("the same physical connection served every scope");
    }

    [Fact]
    public async Task Scalars_row_counts_and_bulk_updates_work_through_the_tenant_prefix()
    {
        var demo = await DemoTenantAsync();
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(demo);
        var count = await db.Products.LongCountAsync(Ct);
        count.Should().BeGreaterThan(0);
        (await db.Database.SqlQuery<long>($"SELECT count(*) AS \"Value\" FROM products").ToListAsync(Ct)).Single().Should().Be(count);
        // ExecuteUpdate outside a transaction: the affected-row count is the UPDATE's, not the prefix's.
        (await db.Products.Where(p => p.Id == Guid.Empty).ExecuteUpdateAsync(s => s.SetProperty(p => p.UpdatedAt, DateTime.UtcNow), Ct)).Should().Be(0);
        var one = await db.Products.OrderBy(p => p.Id).Select(p => new { p.Id, p.UpdatedAt }).FirstAsync(Ct);
        (await db.Products.Where(p => p.Id == one.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.UpdatedAt, one.UpdatedAt), Ct)).Should().Be(1);
    }

    [Fact]
    public async Task Composite_tenant_keys_refuse_a_reference_to_another_tenants_row()
    {
        await using var connection = await OpenAsync(factory.OwnerConnectionString);
        var simple = await ListAsync(connection, """
            SELECT k.conrelid::regclass::text || '.' || k.conname FROM pg_constraint k
             WHERE k.contype = 'f' AND k.connamespace = current_schema()::regnamespace
               AND EXISTS (SELECT 1 FROM pg_attribute a WHERE a.attrelid = k.conrelid AND a.attname = 'tenant_id')
               AND EXISTS (SELECT 1 FROM pg_attribute a WHERE a.attrelid = k.confrelid AND a.attname = 'tenant_id')
               AND NOT ((SELECT attnum FROM pg_attribute WHERE attrelid = k.conrelid AND attname = 'tenant_id') = ANY (k.conkey))
            """);
        simple.Should().BeEmpty("every reference between two tenant tables includes tenant_id");

        var globalUnique = await ListAsync(connection, """
            SELECT c.relname || '.' || ic.relname FROM pg_index i
              JOIN pg_class c ON c.oid = i.indrelid JOIN pg_class ic ON ic.oid = i.indexrelid
             WHERE c.relnamespace = current_schema()::regnamespace AND i.indisunique AND NOT i.indisprimary
               AND EXISTS (SELECT 1 FROM pg_attribute a WHERE a.attrelid = c.oid AND a.attname = 'tenant_id')
               AND NOT ((SELECT attnum FROM pg_attribute WHERE attrelid = c.oid AND attname = 'tenant_id') = ANY (i.indkey))
            """);
        globalUnique.Should().BeEquivalentTo(GlobalUniqueIndexes);

        // Moving a variant to another tenant leaves it pointing at the demo tenant's product: refused by the database
        // itself, even for the migration role that bypasses row-level security.
        var demo = await DemoTenantAsync();
        var other = await CreateTenantAsync();
        await using var transaction = await connection.BeginTransactionAsync(Ct);
        var variant = await ScalarAsync<Guid>(connection, $"SELECT id FROM product_variants WHERE tenant_id = '{demo}' LIMIT 1");
        var cross = () => ExecuteAsync(connection, $"UPDATE product_variants SET tenant_id = '{other}' WHERE id = '{variant}'");
        (await cross.Should().ThrowAsync<PostgresException>()).Which.SqlState.Should().Be("23503");
    }

    [Fact]
    public async Task A_token_of_another_tenant_is_refused_on_a_tenants_domain()
    {
        var demo = await DemoTenantAsync();
        var host = "rls-" + Guid.NewGuid().ToString("N")[..6] + ".test";
        using (var scope = factory.Services.CreateScope())
        {
            using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(demo);
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.TenantDomains.Add(new TenantDomain { TenantId = demo, Host = host });
            await db.SaveChangesAsync(Ct);
        }

        var email = $"rls-{Guid.NewGuid():N}@example.test";
        var otherTenant = await CreateTenantAdminAsync(email);
        // Signed in on an internal address (no tenant domain), then the session is presented on the demo tenant's domain.
        var foreign = await factory.LoginAsync(email);
        (await foreign.GetAsync("/api/auth/me", Ct)).StatusCode.Should().Be(HttpStatusCode.OK);
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        request.Headers.Add("X-Forwarded-Host", host);
        var refused = await foreign.SendAsync(request, Ct);
        refused.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await refused.Content.ReadFromJsonAsync<JsonObject>(Ct))!["code"]!.GetValue<string>().Should().Be(TenantDomainGuard.Code);

        var admin = await factory.LoginAsync();
        using var own = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        own.Headers.Add("X-Forwarded-Host", host);
        (await admin.SendAsync(own, Ct)).StatusCode.Should().Be(HttpStatusCode.OK, "the domain's own tenant goes through");

        using var owner = factory.OwnerServices.CreateScope();
        var journal = await owner.ServiceProvider.GetRequiredService<AppDbContext>().AuditLogs.IgnoreQueryFilters()
            .Where(a => a.TenantId == otherTenant && a.Action == TenantDomainGuard.AuditAction).CountAsync(Ct);
        journal.Should().Be(1, "the attempt is written to the journal of the token's tenant");
    }

    private async Task<Guid> DemoTenantAsync()
    {
        using var scope = factory.Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<AppDbContext>().Tenants.Where(t => t.Slug == DemoSeeder.DemoTenantSlug).Select(t => t.Id).SingleAsync(Ct);
    }

    private async Task<Guid> CreateTenantAsync()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tenant = new Tenant("RLS", "rls-" + Guid.NewGuid().ToString("N")[..8]);
        db.Tenants.Add(tenant);
        await db.SaveChangesAsync(Ct);
        return tenant.Id;
    }

    private async Task<Guid> CreateTenantAdminAsync(string email)
    {
        var tenantId = await CreateTenantAsync();
        using var scope = factory.Services.CreateScope();
        using var _ = scope.ServiceProvider.GetRequiredService<ITenantContext>().Enter(tenantId);
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<User>>();
        var user = new User { TenantId = tenantId, Email = email, UserName = email, FullName = "RLS" };
        (await users.CreateAsync(user, DemoSeeder.DemoPassword)).Succeeded.Should().BeTrue();
        var role = new Role { Name = "Administrator", NormalizedName = "ADMINISTRATOR", TenantId = tenantId, IsSystem = true };
        db.Roles.Add(role);
        db.UserRoles.Add(new IdentityUserRole<Guid> { UserId = user.Id, RoleId = role.Id });
        await db.SaveChangesAsync(Ct);
        return tenantId;
    }

    private static async Task<NpgsqlConnection> OpenAsync(string connectionString)
    {
        var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(Ct);
        return connection;
    }

    private static async Task<T> ScalarAsync<T>(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync(Ct))!;
    }

    private static async Task<List<string>> ListAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(Ct);
        var rows = new List<string>();
        while (await reader.ReadAsync(Ct)) rows.Add(reader.GetString(0));
        return rows;
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(Ct);
    }
}
