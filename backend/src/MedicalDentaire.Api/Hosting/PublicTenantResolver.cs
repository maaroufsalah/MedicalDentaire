using MedicalDentaire.Domain.Tenancy;
using MedicalDentaire.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace MedicalDentaire.Api.Hosting;

/// <summary>
/// Finds the tenant of an anonymous public request (homepage, sign-in branding, contact form) from the host name the
/// visitor typed: a <see cref="TenantDomain"/> row, else the configured fallback tenant (single-tenant installs and
/// local development). Only active tenants are served. Results are cached one minute.
/// </summary>
internal sealed class PublicTenantResolver(AppDbContext db, IMemoryCache cache, IConfiguration configuration)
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
                id = await db.TenantDomains.AsNoTracking().Where(d => d.Host == normalized).Select(d => (Guid?)d.TenantId).FirstOrDefaultAsync(ct);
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

    /// <summary>« Medical.Nocido.com:443 » → « medical.nocido.com »; a leading « www. » is ignored.</summary>
    public static string Normalize(string? host)
    {
        var h = (host ?? "").Trim().ToLowerInvariant();
        var colon = h.LastIndexOf(':');
        if (colon > 0 && !h.EndsWith(']')) h = h[..colon];
        return h.StartsWith("www.", StringComparison.Ordinal) ? h[4..] : h;
    }
}
