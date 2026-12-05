using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Tenancy;
using MedicalDentaire.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace MedicalDentaire.Api.Hosting;

/// <summary>
/// Finds the tenant of an anonymous public request (homepage, sign-in branding, contact form) from the host name the
/// visitor typed: a <see cref="TenantDomain"/> row, else the configured fallback tenant (single-tenant installs and
/// local development). Only active tenants are served. Results are cached one minute. Domains are read through
/// <see cref="ITenantDirectory"/>: row-level security hides the tenant_domains rows before a tenant is known.
/// </summary>
internal sealed class PublicTenantResolver(AppDbContext db, ITenantDirectory directory, IMemoryCache cache, IConfiguration configuration)
{
    public async Task<Guid?> ResolveAsync(string? host, CancellationToken ct)
    {
        var normalized = Normalize(host);
        return await cache.GetOrCreateAsync("public-tenant:" + normalized, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
            Guid? id = null;
            if (normalized.Length > 0)
            {
                id = await directory.TenantOfHostAsync(normalized, ct);
            }

            var fallback = configuration["PublicSite:FallbackTenantSlug"];
            if (id is null && !string.IsNullOrWhiteSpace(fallback))
            {
                id = await db.Tenants.AsNoTracking().Where(t => t.Slug == fallback).Select(t => (Guid?)t.Id).FirstOrDefaultAsync(ct);
            }

            return id is null ? null
                : await db.Tenants.AsNoTracking().AnyAsync(t => t.Id == id && t.Status == TenantStatus.Active, ct) ? id : null;
        });
    }

    /// <summary>
    /// Tenant owning this host name through a <see cref="TenantDomain"/> row only (no fallback): on such a host only
    /// that tenant's accounts may sign in. Null for hosts that are no tenant's domain (internal access, development).
    /// </summary>
    public async Task<Guid?> DomainTenantAsync(string? host, CancellationToken ct)
    {
        var normalized = Normalize(host);
        if (normalized.Length == 0) return null;
        return await cache.GetOrCreateAsync("domain-tenant:" + normalized, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1);
            return await directory.TenantOfHostAsync(normalized, ct);
        });
    }

    /// <summary>Host name the visitor typed: X-Forwarded-Host when the web server forwards it, else the Host header.</summary>
    public static string RequestHost(HttpContext http)
    {
        var forwarded = http.Request.Headers["X-Forwarded-Host"].ToString();
        return string.IsNullOrWhiteSpace(forwarded) ? http.Request.Host.Value ?? "" : forwarded.Split(',')[0].Trim();
    }

    /// <summary>« Altima.ma:443 » → « altima.ma »; a leading « www. » is ignored.</summary>
    public static string Normalize(string? host)
    {
        var h = (host ?? "").Trim().ToLowerInvariant();
        var colon = h.LastIndexOf(':');
        if (colon > 0 && !h.EndsWith(']')) h = h[..colon];
        return h.StartsWith("www.", StringComparison.Ordinal) ? h[4..] : h;
    }
}
