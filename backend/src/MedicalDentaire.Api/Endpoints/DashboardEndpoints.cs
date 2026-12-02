using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Dashboard;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Security;

namespace MedicalDentaire.Api.Endpoints;

internal static class DashboardEndpoints
{
    public static void MapDashboard(this IEndpointRouteBuilder api)
    {
        // One call for the whole home page; sections the user cannot view come back null.
        api.MapGet("/dashboard", (IDispatcher d, CancellationToken ct) => d.Query(new GetDashboard(), ct))
            .WithTags("Dashboard").RequirePermission(Permissions.Dashboard.View);
    }
}
