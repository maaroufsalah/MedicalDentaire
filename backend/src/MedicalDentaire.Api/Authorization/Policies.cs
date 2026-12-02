using MedicalDentaire.Application.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.Extensions.Options;

namespace MedicalDentaire.Api.Authorization;

/// <summary>"perm:Module.Action" policies built on demand; evaluated from token claims only (no DB hit).</summary>
internal static class Policies
{
    private const string Prefix = "perm:";

    public static TBuilder RequirePermission<TBuilder>(this TBuilder builder, string permission)
        where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(Prefix + permission).WithMetadata(new PermissionMetadata(permission));

    public static bool TryParse(string policyName, out string permission)
    {
        permission = policyName.StartsWith(Prefix, StringComparison.Ordinal) ? policyName[Prefix.Length..] : "";
        return permission.Length > 0;
    }
}

/// <summary>Endpoint metadata used by the "every endpoint has a permission" test.</summary>
internal sealed record PermissionMetadata(string Permission);

internal sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    public string Permission { get; } = permission;
}

internal sealed class PermissionPolicyProvider(IOptions<AuthorizationOptions> options) : DefaultAuthorizationPolicyProvider(options)
{
    public override async Task<AuthorizationPolicy?> GetPolicyAsync(string policyName) =>
        Policies.TryParse(policyName, out var permission)
            ? new AuthorizationPolicyBuilder().RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(permission)).Build()
            : await base.GetPolicyAsync(policyName);
}

internal sealed class PermissionHandler(ICurrentUser currentUser) : AuthorizationHandler<PermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
    {
        if (currentUser.TenantId is not null && currentUser.Can(requirement.Permission))
        {
            context.Succeed(requirement);
        }
        else
        {
            context.Fail(new AuthorizationFailureReason(this, $"Missing permission {requirement.Permission}."));
        }

        return Task.CompletedTask;
    }
}

/// <summary>401/403 as ProblemDetails with a stable code, like every other error.</summary>
internal sealed class ProblemAuthorizationResultHandler(IProblemDetailsService problemDetails) : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Succeeded)
        {
            await _default.HandleAsync(next, context, policy, authorizeResult);
            return;
        }

        var unauthenticated = authorizeResult.Challenged || context.User.Identity?.IsAuthenticated != true;
        var status = unauthenticated ? StatusCodes.Status401Unauthorized : StatusCodes.Status403Forbidden;
        context.Response.StatusCode = status;
        var problem = new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Status = status,
            Title = unauthenticated ? "Unauthorized" : "Forbidden",
            Detail = unauthenticated ? "Authentication required." : authorizeResult.AuthorizationFailure?.FailureReasons.FirstOrDefault()?.Message,
        };
        problem.Extensions["code"] = unauthenticated ? "UNAUTHENTICATED" : "FORBIDDEN";
        await problemDetails.WriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
    }
}
