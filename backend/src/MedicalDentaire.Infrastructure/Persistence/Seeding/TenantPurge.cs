using MedicalDentaire.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace MedicalDentaire.Infrastructure.Persistence.Seeding;

/// <summary>
/// Hard-deletes every row of one tenant, driven by the EF model so a table added later is purged without touching
/// this code: rows carrying the tenant id, rows without one that hang (directly or through other rows) off those, then
/// the tenant row. Raw SQL on purpose: it skips the soft-delete and tenant filters and the change tracker.
/// </summary>
/// <remarks>
/// Only the demo guide tenant may be purged (hard-coded guard): this is a reset tool, never a way to remove a customer.
/// Must run inside the caller's transaction, so a failure leaves the tenant as it was.
/// </remarks>
public static class TenantPurge
{
    private sealed record Table(string Name, string? Schema, string? TenantColumn, string? KeyColumn)
    {
        public string Sql => Schema is null ? Quote(Name) : $"{Quote(Schema)}.{Quote(Name)}";
    }

    /// <summary><paramref name="ClearColumns"/>: the key's own columns, without the shared tenant_id of a composite tenant key (D142).</summary>
    private sealed record Link(Table Dependent, Table Principal, IReadOnlyList<string> Columns, IReadOnlyList<string> PrincipalColumns, IReadOnlyList<string> ClearColumns, bool Nullable);

    public static async Task<IReadOnlyDictionary<string, int>> PurgeAsync(AppDbContext db, Guid tenantId, string slug, CancellationToken ct)
    {
        if (slug != DemoSeeder.GuideTenantSlug) throw new InvalidOperationException($"Only the '{DemoSeeder.GuideTenantSlug}' tenant can be purged.");
        if (db.Database.CurrentTransaction is null) throw new InvalidOperationException("The purge must run inside a transaction.");
        var actual = await db.Tenants.AsNoTracking().Where(t => t.Id == tenantId).Select(t => t.Slug).SingleAsync(ct);
        if (actual != DemoSeeder.GuideTenantSlug) throw new InvalidOperationException($"Only the '{DemoSeeder.GuideTenantSlug}' tenant can be purged.");

        var (tables, links) = Describe(db.Model);
        var tenants = tables.Values.Single(t => t.Name == db.Model.FindEntityType(typeof(Domain.Tenancy.Tenant))!.GetTableName());

        // Which rows go: the tenant row itself, rows carrying the tenant id, and (to a fixed point) rows without a
        // tenant id that point at rows already going. Each table's scope is a WHERE clause on @tenant ({0}).
        var scope = new Dictionary<Table, string> { [tenants] = $"{Quote(tenants.KeyColumn!)} = {{0}}" };
        foreach (var t in tables.Values.Where(t => t.TenantColumn is not null)) scope[t] = $"{Quote(t.TenantColumn!)} = {{0}}";
        for (var grown = true; grown;)
        {
            grown = false;
            foreach (var group in links.Where(l => l.Dependent.TenantColumn is null && l.Dependent != tenants && !scope.ContainsKey(l.Dependent) && scope.ContainsKey(l.Principal))
                         .GroupBy(l => l.Dependent).ToList())
            {
                scope[group.Key] = string.Join(" OR ", group.Select(l => $"({ColumnList(l.Columns)}) IN (SELECT {ColumnList(l.PrincipalColumns)} FROM {l.Principal.Sql} WHERE {scope[l.Principal]})"));
                grown = true;
            }
        }

        var (order, nullFirst) = DeletionOrder(scope.Keys.ToList(), links.Where(l => scope.ContainsKey(l.Dependent) && scope.ContainsKey(l.Principal)).ToList());

        // Append-only tables (stock journal) refuse DELETE through a trigger. Disabling it is transactional: it comes
        // back on commit or rollback, and the table lock it takes keeps every other session out meanwhile.
        var triggers = new List<(Table Table, string Trigger)>();
        foreach (var t in order)
        {
            var names = await db.Database.SqlQueryRaw<string>(
                "SELECT tgname::text AS \"Value\" FROM pg_trigger WHERE tgrelid = to_regclass({0}) AND NOT tgisinternal", t.Sql).ToListAsync(ct);
            triggers.AddRange(names.Select(n => (t, n)));
        }

        foreach (var (t, trigger) in triggers) await ExecuteAsync(db, $"ALTER TABLE {t.Sql} DISABLE TRIGGER {Quote(trigger)}", null, ct);

        // Self references and cycles: their nullable keys are cleared first, so the deletes below never meet a row
        // still pointed at by another row of the same batch.
        foreach (var l in nullFirst)
        {
            await ExecuteAsync(db, $"UPDATE {l.Dependent.Sql} SET {string.Join(", ", l.ClearColumns.Select(c => $"{Quote(c)} = NULL"))} WHERE {scope[l.Dependent]}", tenantId, ct);
        }

        var deleted = new Dictionary<string, int>();
        foreach (var t in order)
        {
            deleted[t.Name] = await ExecuteAsync(db, $"DELETE FROM {t.Sql} WHERE {scope[t]}", tenantId, ct);
        }

        foreach (var (t, trigger) in triggers) await ExecuteAsync(db, $"ALTER TABLE {t.Sql} ENABLE TRIGGER {Quote(trigger)}", null, ct);
        return deleted;
    }

    /// <summary>Tables of the model (with their tenant column when they have one) and every foreign key between two rows.</summary>
    private static (Dictionary<(string?, string), Table> Tables, List<Link> Links) Describe(IModel model)
    {
        var tables = new Dictionary<(string?, string), Table>();
        Table? TableOf(IEntityType e)
        {
            if (e.GetTableName() is not { } name) return null;
            var key = (e.GetSchema(), name);
            if (tables.TryGetValue(key, out var known)) return known;
            var store = StoreObjectIdentifier.Table(name, e.GetSchema());
            var mapped = model.GetEntityTypes().Where(x => x.GetTableName() == name && x.GetSchema() == e.GetSchema()).ToList();
            var tenant = mapped.Select(x => x.FindProperty(nameof(ITenantOwned.TenantId))?.GetColumnName(store)).FirstOrDefault(c => c is not null);
            var pk = mapped.Select(x => x.FindPrimaryKey()).FirstOrDefault(k => k is { Properties.Count: 1 })?.Properties[0].GetColumnName(store);
            return tables[key] = new Table(name, e.GetSchema(), tenant, pk);
        }

        foreach (var e in model.GetEntityTypes()) TableOf(e);
        var links = new List<Link>();
        foreach (var e in model.GetEntityTypes())
        {
            if (TableOf(e) is not { } dependent) continue;
            var store = StoreObjectIdentifier.Table(dependent.Name, dependent.Schema);
            foreach (var fk in e.GetForeignKeys())
            {
                if (TableOf(fk.PrincipalEntityType) is not { } principal) continue;
                var columns = fk.Properties.Select(p => p.GetColumnName(store)!).ToList();
                var principalStore = StoreObjectIdentifier.Table(principal.Name, principal.Schema);
                var principalColumns = fk.PrincipalKey.Properties.Select(p => p.GetColumnName(principalStore)!).ToList();

                // Table splitting / owned types sharing the row: the "key" points at the row itself.
                if (dependent == principal && columns.SequenceEqual(principalColumns)) continue;
                // Composite tenant keys (tenant_id, x_id): only x_id is cleared to break a cycle; tenant_id stays.
                var own = fk.Properties.Where(p => p.GetColumnName(store) != dependent.TenantColumn).ToList();
                links.Add(new Link(dependent, principal, columns, principalColumns, own.Select(p => p.GetColumnName(store)!).ToList(),
                    own.Count > 0 && own.All(p => p.IsNullable)));
            }
        }

        return (tables, links);
    }

    /// <summary>
    /// Children before parents (topological order on the foreign keys). A self reference or a cycle is broken on a
    /// nullable key of a table carrying the tenant id (cleared before the deletes); anything else cannot be purged safely.
    /// </summary>
    private static (List<Table> Order, List<Link> NullFirst) DeletionOrder(List<Table> tables, List<Link> links)
    {
        var nullFirst = links.Where(l => l.Dependent == l.Principal).ToList();
        var edges = links.Except(nullFirst).ToList();
        var order = new List<Table>();
        var left = tables.ToHashSet();
        while (left.Count > 0)
        {
            // A table can go once no remaining table still points at it.
            var free = left.Where(t => !edges.Any(e => e.Principal == t && left.Contains(e.Dependent))).OrderBy(t => t.Name, StringComparer.Ordinal).ToList();
            if (free.Count == 0)
            {
                var breakable = edges.FirstOrDefault(e => left.Contains(e.Dependent) && left.Contains(e.Principal) && e.Nullable && e.Dependent.TenantColumn is not null)
                    ?? throw new InvalidOperationException($"Foreign-key cycle without a nullable key between: {string.Join(", ", left.Select(t => t.Name))}.");
                edges.Remove(breakable);
                nullFirst.Add(breakable);
                continue;
            }

            order.AddRange(free);
            left.ExceptWith(free);
        }

        var notNullable = nullFirst.FirstOrDefault(l => !l.Nullable || l.Dependent.TenantColumn is null);
        if (notNullable is not null) throw new InvalidOperationException($"{notNullable.Dependent.Name} references itself through a required key: it cannot be purged safely.");
        return (order, nullFirst);
    }

    /// <summary>
    /// Statements built from the model's own table and column names (quoted), never from user input; the tenant id is
    /// always a parameter ({0}).
    /// </summary>
    private static Task<int> ExecuteAsync(AppDbContext db, string sql, Guid? tenantId, CancellationToken ct) =>
        tenantId is { } id ? db.Database.ExecuteSqlRawAsync(sql, [id], ct) : db.Database.ExecuteSqlRawAsync(sql, ct);

    private static string ColumnList(IEnumerable<string> columns) => string.Join(", ", columns.Select(Quote));

    private static string Quote(string identifier) => "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}
