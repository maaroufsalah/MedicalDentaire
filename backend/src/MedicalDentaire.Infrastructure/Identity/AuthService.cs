using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Tenancy;
using MedicalDentaire.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Identity;

/// <param name="CompanyName">Name the tenant shows (trade name, else legal name, else tenant name): ERP header.</param>
/// <param name="LogoFileId">Tenant logo (public file), null when none.</param>
public sealed record SessionUser(Guid Id, Guid TenantId, string Email, string FullName, string Locale, string Theme, string TenantName, IReadOnlyCollection<string> Permissions,
    string CompanyName = "", Guid? LogoFileId = null, Application.Settings.ResolvedBrandLogos? Logos = null,
    string Palette = Application.Settings.Palettes.Default, string? PreferredPalette = null,
    string DefaultPalette = Application.Settings.Palettes.Default, bool AllowUserPalette = true);

public sealed record LoginResult(IssuedTokens Tokens, SessionUser User);

/// <summary>Login, refresh rotation and logout on top of ASP.NET Identity.</summary>
public sealed class AuthService(
    AppDbContext db,
    UserManager<User> userManager,
    JwtTokenService tokens,
    ITenantContext tenantContext,
    ITenantDirectory directory,
    Application.Settings.IBrandingReader brandingReader)
{
    public const string AdministratorRole = "Administrator";
    private const int MaxSessionsPerUser = 10;

    public async Task<LoginResult> LoginAsync(string email, string password, string? ip, string? userAgent, CancellationToken cancellationToken, Guid? hostTenantId = null)
    {
        var normalized = userManager.NormalizeEmail(email);
        // Before login the tenant is unknown: email is globally unique, so its tenant comes from the directory
        // (row-level security hides other tenants' users); the account itself is then read inside that tenant.
        var tenantId = await directory.TenantOfUserEmailAsync(normalized ?? "", cancellationToken);

        // Same error for unknown email, wrong password and disabled account: no account enumeration.
        var invalid = new DomainException("INVALID_CREDENTIALS", "Invalid email or password.");
        if (tenantId is null) throw invalid;
        // On a tenant's own domain only that tenant's accounts sign in (an internal test tenant stays internal).
        // Same error as a wrong password, and no lockout count: the password was not even checked.
        if (hostTenantId is { } hostTenant && hostTenant != tenantId) throw invalid;

        using var _ = tenantContext.Enter(tenantId.Value);
        var user = await db.Users.FirstOrDefaultAsync(u => u.NormalizedEmail == normalized, cancellationToken);
        if (user is null || !user.IsActive) throw invalid;
        if (await userManager.IsLockedOutAsync(user))
        {
            throw new DomainException("ACCOUNT_LOCKED", "Too many failed attempts. Try again in a few minutes.");
        }

        if (!await userManager.CheckPasswordAsync(user, password))
        {
            await userManager.AccessFailedAsync(user);
            throw invalid;
        }

        await userManager.ResetAccessFailedCountAsync(user);
        user.LastLoginAt = DateTime.UtcNow;
        var result = await IssueAsync(user, ip, userAgent, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task<LoginResult> RefreshAsync(string refreshToken, string? ip, string? userAgent, CancellationToken cancellationToken)
    {
        var hash = JwtTokenService.Hash(refreshToken);
        var stored = await db.RefreshTokens.AsNoTracking().FirstOrDefaultAsync(t => t.TokenHash == hash, cancellationToken);
        var expired = new DomainException("SESSION_EXPIRED", "Session expired. Please sign in again.");
        if (stored is null) throw expired;

        // Atomic single use: only the request that actually deletes the row may continue.
        var consumed = await db.RefreshTokens.Where(t => t.Id == stored.Id).ExecuteDeleteAsync(cancellationToken);
        if (consumed == 0 || stored.ExpiresAt <= DateTime.UtcNow) throw expired;

        var tenantId = await directory.TenantOfUserAsync(stored.UserId, cancellationToken);
        if (tenantId is null) throw expired;
        using var _ = tenantContext.Enter(tenantId.Value);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == stored.UserId, cancellationToken);
        if (user is null || !user.IsActive) throw expired;
        var result = await IssueAsync(user, ip, userAgent, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return result;
    }

    public async Task LogoutAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken)) return;
        var hash = JwtTokenService.Hash(refreshToken);
        await db.RefreshTokens.Where(t => t.TokenHash == hash).ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<SessionUser> GetSessionUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Id == userId, cancellationToken)
            ?? throw new NotFoundException("User", userId);
        return await DescribeAsync(user, cancellationToken);
    }

    /// <summary>Permissions granted by the user's roles; the Administrator role always has all of them.</summary>
    public async Task<IReadOnlyCollection<string>> PermissionsOfAsync(Guid userId, CancellationToken cancellationToken)
    {
        var roleIds = await db.UserRoles.Where(r => r.UserId == userId).Select(r => r.RoleId).ToListAsync(cancellationToken);
        var roles = await db.Roles.Where(r => roleIds.Contains(r.Id))
            .Include(r => r.Permissions).ToListAsync(cancellationToken);
        if (roles.Any(r => r.IsSystem && r.Name == AdministratorRole)) return Permissions.All;
        return roles.SelectMany(r => r.Permissions.Select(p => p.Permission)).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToList();
    }

    private async Task<LoginResult> IssueAsync(User user, string? ip, string? userAgent, CancellationToken cancellationToken)
    {
        var sessionUser = await DescribeAsync(user, cancellationToken);
        var issued = tokens.Issue(new AccessTokenClaims(user.Id, user.TenantId, user.Email!, user.FullName, sessionUser.Permissions), DateTime.UtcNow);

        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = user.Id,
            TokenHash = JwtTokenService.Hash(issued.RefreshToken),
            CreatedAt = DateTime.UtcNow,
            ExpiresAt = issued.RefreshExpiresAt,
            Ip = ip,
            UserAgent = userAgent is { Length: > 300 } ? userAgent[..300] : userAgent,
        });

        // Keep the table small: drop expired tokens and the oldest sessions above the cap.
        var keep = await db.RefreshTokens.Where(t => t.UserId == user.Id && t.ExpiresAt > DateTime.UtcNow)
            .OrderByDescending(t => t.CreatedAt).Select(t => t.Id).Take(MaxSessionsPerUser - 1).ToListAsync(cancellationToken);
        await db.RefreshTokens.Where(t => t.UserId == user.Id && !keep.Contains(t.Id)).ExecuteDeleteAsync(cancellationToken);

        return new LoginResult(issued, sessionUser);
    }

    private async Task<SessionUser> DescribeAsync(User user, CancellationToken cancellationToken)
    {
        var permissions = await PermissionsOfAsync(user.Id, cancellationToken);
        var tenantName = await db.Tenants.Where(t => t.Id == user.TenantId).Select(t => t.Name).FirstAsync(cancellationToken);
        var company = await db.CompanyProfiles.AsNoTracking()
            .Where(p => p.TenantId == user.TenantId).FirstOrDefaultAsync(cancellationToken);
        var slots = await brandingReader.SlotsAsync(user.TenantId, cancellationToken);
        var branding = Application.Showcase.TenantBranding.Of(company, tenantName, slots);
        var allowPalette = company?.AllowUserPalette ?? true;
        var defaultPalette = Application.Settings.Palettes.Effective(null, company?.DefaultPalette, false);
        return new SessionUser(user.Id, user.TenantId, user.Email!, user.FullName, user.PreferredLocale, user.PreferredTheme, tenantName, permissions,
            branding.Name, branding.LogoId, branding.Logos,
            Application.Settings.Palettes.Effective(user.PreferredPalette, company?.DefaultPalette, allowPalette),
            user.PreferredPalette, defaultPalette, allowPalette);
    }
}
