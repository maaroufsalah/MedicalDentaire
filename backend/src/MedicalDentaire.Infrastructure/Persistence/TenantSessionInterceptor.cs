using System.Data.Common;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage;

namespace MedicalDentaire.Infrastructure.Persistence;

/// <summary>
/// Hands the tenant of the current scope to PostgreSQL row-level security (policy <c>tenant_isolation</c>, setting
/// <c>app.tenant_id</c>) for every command EF sends, always transaction-local (<c>set_config(..., true)</c>, the
/// function form of <c>SET LOCAL</c>), so the value dies with the transaction and a pooled connection never carries a
/// tenant to its next user — not even after an exception (rollback) or a missing reset.
/// <list type="bullet">
/// <item>Inside a transaction (every SaveChanges: <see cref="AutoTransactionBehavior.Always"/>, and explicit
/// transactions): one <c>set_config</c> command as soon as the transaction starts (<see cref="TransactionStart"/>, so
/// before any savepoint whose rollback would undo it), repeated before a command only if the scope's tenant changed
/// since.</item>
/// <item>Outside a transaction (plain queries, ExecuteUpdate/ExecuteDelete): the command is prefixed with an anonymous
/// <c>DO</c> block. Npgsql sends the statements of one command as a single batch (one Sync), which PostgreSQL runs as
/// one implicit transaction, so the local setting covers the query and ends with it. <c>DO</c> returns no result
/// set and no row count: readers, scalars and affected-row counts are unchanged, and no round-trip is added.</item>
/// </list>
/// No tenant in scope sets an empty value: the policies then match nothing and refuse every insert (fail closed).
/// Migrations run as the owner role (which bypasses RLS) and are left untouched.
/// </summary>
internal sealed class TenantSessionInterceptor : DbCommandInterceptor
{
    public const string Setting = "app.tenant_id";

    // Tenant last set inside each open transaction; entries vanish with the transaction objects.
    private static readonly ConditionalWeakTable<DbTransaction, StrongBox<Guid>> Applied = new();

    public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Apply(command, eventData);
        return result;
    }

    public override async ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        await ApplyAsync(command, eventData, cancellationToken);
        return result;
    }

    public override InterceptionResult<int> NonQueryExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        Apply(command, eventData);
        return result;
    }

    public override async ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        await ApplyAsync(command, eventData, cancellationToken);
        return result;
    }

    public override InterceptionResult<object> ScalarExecuting(DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        Apply(command, eventData);
        return result;
    }

    public override async ValueTask<InterceptionResult<object>> ScalarExecutingAsync(DbCommand command, CommandEventData eventData,
        InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        await ApplyAsync(command, eventData, cancellationToken);
        return result;
    }

    private static void Apply(DbCommand command, CommandEventData eventData)
    {
        if (Plan(command, eventData) is not { } plan) return;
        if (plan.Transaction is null)
        {
            command.CommandText = Prefix(plan.Tenant) + command.CommandText;
            return;
        }

        using var set = SetCommand(command.Connection!, plan);
        set.ExecuteNonQuery();
        Remember(plan);
    }

    private static async ValueTask ApplyAsync(DbCommand command, CommandEventData eventData, CancellationToken ct)
    {
        if (Plan(command, eventData) is not { } plan) return;
        if (plan.Transaction is null)
        {
            command.CommandText = Prefix(plan.Tenant) + command.CommandText;
            return;
        }

        await using var set = SetCommand(command.Connection!, plan);
        await set.ExecuteNonQueryAsync(ct);
        Remember(plan);
    }

    private readonly record struct Step(Guid Tenant, DbTransaction? Transaction);

    /// <summary>Sets the tenant when EF opens or adopts a transaction, ahead of any savepoint.</summary>
    internal sealed class TransactionStart : DbTransactionInterceptor
    {
        public override DbTransaction TransactionStarted(DbConnection connection, TransactionEndEventData eventData, DbTransaction result)
        {
            Set(connection, eventData.Context, result);
            return result;
        }

        public override async ValueTask<DbTransaction> TransactionStartedAsync(DbConnection connection, TransactionEndEventData eventData, DbTransaction result,
            CancellationToken cancellationToken = default)
        {
            await SetAsync(connection, eventData.Context, result, cancellationToken);
            return result;
        }

        public override DbTransaction TransactionUsed(DbConnection connection, TransactionEventData eventData, DbTransaction result)
        {
            Set(connection, eventData.Context, result);
            return result;
        }

        public override async ValueTask<DbTransaction> TransactionUsedAsync(DbConnection connection, TransactionEventData eventData, DbTransaction result,
            CancellationToken cancellationToken = default)
        {
            await SetAsync(connection, eventData.Context, result, cancellationToken);
            return result;
        }

        private static void Set(DbConnection connection, DbContext? context, DbTransaction transaction)
        {
            if (context is not AppDbContext app) return;
            var plan = new Step(app.CurrentTenantId, transaction);
            using var set = SetCommand(connection, plan);
            set.ExecuteNonQuery();
            Remember(plan);
        }

        private static async ValueTask SetAsync(DbConnection connection, DbContext? context, DbTransaction transaction, CancellationToken ct)
        {
            if (context is not AppDbContext app) return;
            var plan = new Step(app.CurrentTenantId, transaction);
            await using var set = SetCommand(connection, plan);
            await set.ExecuteNonQueryAsync(ct);
            Remember(plan);
        }
    }

    private static Step? Plan(DbCommand command, CommandEventData eventData)
    {
        if (eventData.Context is not AppDbContext context || eventData.CommandSource == CommandSource.Migrations) return null;
        var tenant = context.CurrentTenantId;
        var transaction = command.Transaction ?? context.Database.CurrentTransaction?.GetDbTransaction();
        if (transaction is null)
        {
            // A write batch outside a transaction would get the prefix as its first statement, which shifts the
            // per-statement row counts EF checks for concurrency; AutoTransactionBehavior.Always rules it out.
            if (eventData.CommandSource == CommandSource.SaveChanges)
            {
                throw new InvalidOperationException("SaveChanges must run inside a transaction (row-level security).");
            }

            return new Step(tenant, null);
        }

        return Applied.TryGetValue(transaction, out var done) && done.Value == tenant ? null : new Step(tenant, transaction);
    }

    private static DbCommand SetCommand(DbConnection connection, Step plan)
    {
        var set = connection.CreateCommand();
        set.Transaction = plan.Transaction;
        set.CommandText = $"SELECT set_config('{Setting}', @tenant, true)";
        var parameter = set.CreateParameter();
        parameter.ParameterName = "tenant";
        parameter.Value = Value(plan.Tenant);
        set.Parameters.Add(parameter);
        return set;
    }

    private static void Remember(Step plan) => Applied.AddOrUpdate(plan.Transaction!, new StrongBox<Guid>(plan.Tenant));

    /// <summary>The Guid is formatted by .NET ("D": hex digits and dashes only), so inlining it cannot inject SQL.</summary>
    private static string Prefix(Guid tenant) =>
        $"DO 'BEGIN PERFORM set_config(''{Setting}'', ''{Value(tenant)}'', true); END';\n";

    private static string Value(Guid tenant) => tenant == Guid.Empty ? "" : tenant.ToString("D");
}
