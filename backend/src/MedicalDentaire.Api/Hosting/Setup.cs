using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Infrastructure.Identity;
using MedicalDentaire.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;
using Serilog.Formatting.Compact;

namespace MedicalDentaire.Api.Hosting;

internal static class Setup
{
    public const string AccessCookie = "md_at";
    public const string RefreshCookie = "md_rt";

    /// <summary>
    /// Non-secret marker readable by the web server: "a refreshable session exists". It lets page
    /// navigation tell a short-lived expired access token (refresh it) from no session at all (login).
    /// </summary>
    public const string SessionMarkerCookie = "md_session";
    public const string AuthRateLimit = "auth";

    /// <summary>Anonymous reads of the public site (pages are cached by the web server, so real visitors rarely reach it).</summary>
    public const string PublicReadRateLimit = "public-read";

    /// <summary>Public contact form: a few messages per visitor IP, against floods.</summary>
    public const string ContactRateLimit = "public-contact";

    public static void ConfigureSerilog(LoggerConfiguration logger, IConfiguration configuration, IServiceProvider services)
    {
        logger.ReadFrom.Configuration(configuration)
            .ReadFrom.Services(services)
            .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", LogEventLevel.Warning)
            .Enrich.FromLogContext()
            .Enrich.WithProperty("Application", "MedicalDentaire.Api");
        if (configuration.GetValue("Serilog:Json", true)) logger.WriteTo.Console(new RenderedCompactJsonFormatter());
        else logger.WriteTo.Console();
    }

    public static IServiceCollection AddApiServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Row-level security: never run on a role that bypasses it (D143).
        services.AddHostedService<DatabaseRoleGuard>();
        services.ConfigureHttpJsonOptions(o =>
        {
            o.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
            o.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.Never;
        });
        services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx =>
            ctx.ProblemDetails.Extensions["traceId"] = ctx.HttpContext.TraceIdentifier);
        services.AddExceptionHandler<Errors.GlobalExceptionHandler>();
        services.AddOpenApi();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = JwtTokenService.Issuer,
                ValidAudience = JwtTokenService.Audience,
                IssuerSigningKey = JwtTokenService.SigningKey(configuration),
                ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
                ClockSkew = TimeSpan.FromSeconds(30),
                NameClaimType = ClaimNames.Name,
            };
            options.Events = new JwtBearerEvents
            {
                // httpOnly cookie for the web app; Bearer header still works for tests and tools.
                OnMessageReceived = ctx =>
                {
                    if (string.IsNullOrEmpty(ctx.Token) && ctx.Request.Cookies.TryGetValue(AccessCookie, out var token)) ctx.Token = token;
                    return Task.CompletedTask;
                },
            };
        });
        services.AddAuthorization();
        services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.AddScoped<IAuthorizationHandler, PermissionHandler>();
        services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationMiddlewareResultHandler, ProblemAuthorizationResultHandler>();

        // Behind Nginx on the same host: trust X-Forwarded-* from loopback (the default known proxy) so the
        // auth rate limit partitions by the real client IP instead of 127.0.0.1.
        services.Configure<Microsoft.AspNetCore.Builder.ForwardedHeadersOptions>(o =>
            o.ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto);

        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton(services, TimeProvider.System);
        services.AddSingleton<LoginThrottle>();

        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy(AuthRateLimit, ctx =>
            {
                var ip = ctx.Connection.RemoteIpAddress?.ToString();
                // Acceptance-test runner only (never in Production): see LoginThrottle.IsExempt.
                if (ctx.RequestServices.GetRequiredService<LoginThrottle>().IsExempt(ip)) return RateLimitPartition.GetNoLimiter("exempt");
                return RateLimitPartition.GetFixedWindowLimiter(ip ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = configuration.GetValue("RateLimit:AuthPerMinute", 20), Window = TimeSpan.FromMinutes(1) });
            });
            o.AddPolicy(PublicReadRateLimit, ctx => RateLimitPartition.GetFixedWindowLimiter(
                ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = configuration.GetValue("RateLimit:PublicReadPerMinute", 600), Window = TimeSpan.FromMinutes(1) }));
            o.AddPolicy(ContactRateLimit, ctx => RateLimitPartition.GetFixedWindowLimiter(
                ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = configuration.GetValue("RateLimit:ContactPer10Minutes", 5), Window = TimeSpan.FromMinutes(10) }));
        });
        services.AddMemoryCache();
        services.AddScoped<PublicTenantResolver>();
        return services;
    }

    /// <summary>Refuse to boot with a missing or weak signing secret rather than failing every request later.</summary>
    public static void ThrowIfMisconfigured(IConfiguration configuration)
    {
        var secret = configuration["Jwt:Secret"];
        if (string.IsNullOrEmpty(secret) || Encoding.UTF8.GetByteCount(secret) < JwtTokenService.MinimumSecretBytes)
        {
            throw new InvalidOperationException($"Jwt:Secret (env Jwt__Secret) must be at least {JwtTokenService.MinimumSecretBytes} bytes.");
        }
    }

    public static void SetAuthCookies(HttpContext context, IssuedTokens tokens)
    {
        var secure = !context.RequestServices.GetRequiredService<IWebHostEnvironment>().IsDevelopment();
        // Same-origin app (web and API behind one host): Strict costs nothing outside development.
        var sameSite = secure ? SameSiteMode.Strict : SameSiteMode.Lax;
        context.Response.Cookies.Append(AccessCookie, tokens.AccessToken, new CookieOptions
        {
            HttpOnly = true, Secure = secure, SameSite = sameSite, Path = "/", Expires = tokens.AccessExpiresAt, IsEssential = true,
        });
        context.Response.Cookies.Append(RefreshCookie, tokens.RefreshToken, new CookieOptions
        {
            // Only sent to the auth endpoints: the long-lived token never travels with ordinary API calls.
            HttpOnly = true, Secure = secure, SameSite = SameSiteMode.Strict, Path = "/api/auth", Expires = tokens.RefreshExpiresAt, IsEssential = true,
        });
        context.Response.Cookies.Append(SessionMarkerCookie, "1", new CookieOptions
        {
            HttpOnly = false, Secure = secure, SameSite = sameSite, Path = "/", Expires = tokens.RefreshExpiresAt, IsEssential = true,
        });
    }

    public static void ClearAuthCookies(HttpContext context)
    {
        context.Response.Cookies.Delete(AccessCookie, new CookieOptions { Path = "/" });
        context.Response.Cookies.Delete(RefreshCookie, new CookieOptions { Path = "/api/auth" });
        context.Response.Cookies.Delete(SessionMarkerCookie, new CookieOptions { Path = "/" });
    }
}
