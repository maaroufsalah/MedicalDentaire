using MedicalDentaire.Api.Hosting;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Settings;
using MedicalDentaire.Infrastructure.Identity;
using MedicalDentaire.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Api.Endpoints;

internal static class AuthEndpoints
{
    public sealed record LoginRequest(string Email, string Password);
    public sealed record PreferencesRequest(string? Locale, string? Theme, string? Palette = null);
    public sealed record SessionResponse(SessionUser User, DateTime AccessExpiresAt);

    public static void MapAuth(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/auth").WithTags("Auth");

        group.MapPost("/login", async (LoginRequest request, AuthService auth, LoginThrottle throttle, PublicTenantResolver domains, HttpContext http, CancellationToken ct) =>
        {
            var ip = Ip(http);
            throttle.ThrowIfBlocked(ip);
            LoginResult result;
            try
            {
                var hostTenant = await domains.DomainTenantAsync(PublicHost(http), ct);
                result = await auth.LoginAsync(request.Email ?? "", request.Password ?? "", ip, UserAgent(http), ct, hostTenant);
            }
            catch (Domain.DomainException e) when (e.Code is "INVALID_CREDENTIALS" or "ACCOUNT_LOCKED")
            {
                throttle.RecordFailure(ip);
                throw;
            }

            throttle.Reset(ip);
            Setup.SetAuthCookies(http, result.Tokens);
            return Results.Ok(new SessionResponse(result.User, result.Tokens.AccessExpiresAt));
        }).AllowAnonymous().RequireRateLimiting(Setup.AuthRateLimit);

        group.MapPost("/refresh", async (AuthService auth, HttpContext http, CancellationToken ct) =>
        {
            var token = http.Request.Cookies[Setup.RefreshCookie];
            if (string.IsNullOrEmpty(token))
            {
                return Results.Problem(statusCode: 401, title: "Unauthorized", detail: "No session.", extensions: new Dictionary<string, object?> { ["code"] = "SESSION_EXPIRED" });
            }

            try
            {
                var result = await auth.RefreshAsync(token, Ip(http), UserAgent(http), ct);
                Setup.SetAuthCookies(http, result.Tokens);
                return Results.Ok(new SessionResponse(result.User, result.Tokens.AccessExpiresAt));
            }
            catch (Domain.DomainException)
            {
                Setup.ClearAuthCookies(http);
                throw;
            }
        }).AllowAnonymous().RequireRateLimiting(Setup.AuthRateLimit);

        group.MapPost("/logout", async (AuthService auth, HttpContext http, CancellationToken ct) =>
        {
            await auth.LogoutAsync(http.Request.Cookies[Setup.RefreshCookie], ct);
            Setup.ClearAuthCookies(http);
            return Results.NoContent();
        }).AllowAnonymous();

        group.MapGet("/me", async (AuthService auth, ICurrentUser user, CancellationToken ct) =>
            Results.Ok(await auth.GetSessionUserAsync(user.UserId!.Value, ct))).RequireAuthorization();

        group.MapPut("/me/preferences", async (PreferencesRequest request, AppDbContext db, ICurrentUser user, CancellationToken ct) =>
        {
            var entity = await db.Users.FirstAsync(u => u.Id == user.UserId, ct);
            if (request.Locale is "fr" or "ar" or "en") entity.PreferredLocale = request.Locale;
            if (request.Theme is "light" or "dark" or "system") entity.PreferredTheme = request.Theme;
            // Palette: "default" (or empty) follows the tenant again; ignored when the tenant imposes its palette.
            if (request.Palette is not null)
            {
                var allowed = await db.CompanyProfiles.Select(p => (bool?)p.AllowUserPalette).FirstOrDefaultAsync(ct) ?? true;
                if (allowed && (request.Palette is "" or "default")) entity.PreferredPalette = null;
                else if (allowed && Palettes.IsKnown(request.Palette)) entity.PreferredPalette = request.Palette;
            }
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequireAuthorization();
    }

    private static string? Ip(HttpContext http) => http.Connection.RemoteIpAddress?.ToString();

    /// <summary>Host the visitor typed: Nginx and the web server's /api rewrite both pass it as X-Forwarded-Host.</summary>
    private static string PublicHost(HttpContext http)
    {
        var forwarded = http.Request.Headers["X-Forwarded-Host"].ToString();
        return string.IsNullOrWhiteSpace(forwarded) ? http.Request.Host.Value ?? "" : forwarded.Split(',')[0].Trim();
    }

    private static string? UserAgent(HttpContext http) => http.Request.Headers.UserAgent.ToString();
}
