using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Infrastructure.Persistence;
using MedicalDentaire.Infrastructure.Tenancy;

namespace MedicalDentaire.Api.Hosting;

/// <summary>
/// Token tenant ↔ domain tenant (D144): a request reaching a tenant's own domain (a <c>tenant_domains</c> row) must carry
/// a token of that same tenant. Otherwise it is refused with 403 <c>TENANT_MISMATCH</c> before any endpoint runs (no
/// refresh loop, unlike a 401), logged as a security warning and written to the activity journal of the token's
/// tenant. Hosts that are no tenant's domain (internal access, development) are not concerned. Runs after
/// authentication on every request, anonymous ones included (nothing to compare there).
/// </summary>
internal sealed class TenantDomainGuard(RequestDelegate next, ILogger<TenantDomainGuard> logger)
{
    public const string Code = "TENANT_MISMATCH";
    public const string AuditAction = "CrossTenantAccessRefused";

    public async Task InvokeAsync(HttpContext http, PublicTenantResolver domains)
    {
        if (http.User.Identity?.IsAuthenticated == true)
        {
            var host = PublicTenantResolver.RequestHost(http);
            var domainTenant = await domains.DomainTenantAsync(host, http.RequestAborted);
            var tokenTenant = Guid.TryParse(http.User.FindFirst(ClaimNames.Tenant)?.Value, out var t) ? t : (Guid?)null;
            if (domainTenant is { } expected && tokenTenant != expected)
            {
                await RefuseAsync(http, host, expected, tokenTenant);
                return;
            }
        }

        await next(http);
    }

    private async Task RefuseAsync(HttpContext http, string host, Guid domainTenant, Guid? tokenTenant)
    {
        var userId = http.User.FindFirst(ClaimNames.Subject)?.Value;
        logger.LogWarning("SECURITY cross-tenant request refused: host {Host} belongs to tenant {DomainTenant}, token of tenant {TokenTenant}, user {UserId}, {Method} {Path}",
            host, domainTenant, tokenTenant, userId, http.Request.Method, http.Request.Path.Value);

        if (tokenTenant is not null)
        {
            try
            {
                // Journal of the token's tenant (the scope's tenant comes from the token): its administrators see the attempt.
                var services = http.RequestServices;
                services.GetRequiredService<IAuditTrail>().Record(AuditAction, "User", Guid.TryParse(userId, out var u) ? u : null,
                    new { host, method = http.Request.Method, path = http.Request.Path.Value });
                await services.GetRequiredService<AppDbContext>().SaveChangesAsync(http.RequestAborted);
            }
            catch (Exception ex) when (!http.RequestAborted.IsCancellationRequested)
            {
                logger.LogError(ex, "Could not journal the refused cross-tenant request");
            }
        }

        http.Response.StatusCode = StatusCodes.Status403Forbidden;
        var problem = new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "Forbidden",
            Detail = "This session belongs to another organisation than this address.",
        };
        problem.Extensions["code"] = Code;
        await http.RequestServices.GetRequiredService<IProblemDetailsService>()
            .WriteAsync(new ProblemDetailsContext { HttpContext = http, ProblemDetails = problem });
    }
}
