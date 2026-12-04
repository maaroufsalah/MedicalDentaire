namespace MedicalDentaire.Application.Abstractions;

/// <summary>The authenticated caller, read from the access token claims (no DB access).</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid? UserId { get; }
    Guid? TenantId { get; }
    string? Email { get; }
    IReadOnlyCollection<string> Permissions { get; }
    bool Can(string permission);
}

/// <summary>
/// Tenant of the current unit of work. HTTP requests take it from the token; background jobs
/// and the seeder enter it explicitly with <see cref="Enter"/>.
/// </summary>
public interface ITenantContext
{
    Guid? TenantId { get; }
    IDisposable Enter(Guid tenantId);
}

public interface ITransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}

public interface IUnitOfWork
{
    /// <summary>Starts a transaction, or returns null when an outer one is already open (the caller joins it).</summary>
    Task<ITransaction?> BeginTransactionAsync(CancellationToken cancellationToken);
}

/// <summary>Explicit audit of sensitive business actions (on top of the automatic change trail).</summary>
public interface IAuditTrail
{
    void Record(string action, string entityType, Guid? entityId, object? details = null);
}

/// <summary>
/// Raw byte store addressed by a relative key (« tenants/{tenantId}/branding/{guid}.png »). Local disk today
/// (<c>Storage:Provider=Local</c>); an object store (S3-compatible) can be plugged in through configuration later.
/// Callers never build keys from user input: <see cref="Files.FileKeys"/> does.
/// </summary>
public interface IFileStorage
{
    Task SaveAsync(string key, Stream content, CancellationToken cancellationToken);
    Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken);
    Task DeleteAsync(string key, CancellationToken cancellationToken);

    /// <summary>Keys under a prefix last written before <paramref name="olderThan"/> (purge of temporary exports).</summary>
    IAsyncEnumerable<string> ListOlderThanAsync(string prefix, DateTime olderThan, CancellationToken cancellationToken);
}
