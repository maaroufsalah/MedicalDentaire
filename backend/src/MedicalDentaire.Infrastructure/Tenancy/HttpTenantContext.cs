using System.Security.Claims;
using MedicalDentaire.Application.Abstractions;
using Microsoft.AspNetCore.Http;

namespace MedicalDentaire.Infrastructure.Tenancy;

public static class ClaimNames
{
    public const string Subject = "sub";
    public const string Email = "email";
    public const string Name = "name";
    public const string Tenant = "tenant_id";
    public const string Permission = "perm";
}

/// <summary>
/// Tenant of the current scope: an explicit <see cref="Enter"/> (jobs, seeding, login) wins,
/// otherwise the "tenant_id" claim of the authenticated request. Never a header or query value.
/// </summary>
internal sealed class HttpTenantContext(IHttpContextAccessor accessor) : ITenantContext
{
    private Guid? _override;

    public Guid? TenantId => _override ?? ReadClaim(accessor.HttpContext?.User);

    public IDisposable Enter(Guid tenantId)
    {
        var previous = _override;
        _override = tenantId;
        return new Scope(() => _override = previous);
    }

    internal static Guid? ReadClaim(ClaimsPrincipal? user) =>
        user?.Identity?.IsAuthenticated == true && Guid.TryParse(user.FindFirstValue(ClaimNames.Tenant), out var id) ? id : null;

    private sealed class Scope(Action dispose) : IDisposable
    {
        public void Dispose() => dispose();
    }
}

internal sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => accessor.HttpContext?.User;

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public Guid? UserId => IsAuthenticated && Guid.TryParse(Principal!.FindFirstValue(ClaimNames.Subject), out var id) ? id : null;

    public Guid? TenantId => HttpTenantContext.ReadClaim(Principal);

    public string? Email => Principal?.FindFirstValue(ClaimNames.Email);

    public IReadOnlyCollection<string> Permissions =>
        Principal?.FindAll(ClaimNames.Permission).Select(c => c.Value).ToHashSet(StringComparer.Ordinal) ?? [];

    public bool Can(string permission) => Principal?.HasClaim(ClaimNames.Permission, permission) == true;
}
