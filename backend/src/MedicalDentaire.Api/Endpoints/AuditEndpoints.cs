using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Accounting;
using MedicalDentaire.Application.Audit;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Security;

namespace MedicalDentaire.Api.Endpoints;

internal static class AuditEndpoints
{
    /// <summary>Rows already rendered by the screen (reader's language), written as an Excel sheet.</summary>
    public sealed record SheetRequest(string Title, string FileName, IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<string?>> Rows);

    public static void MapAudit(this IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/audit-logs").WithTags("Audit");
        g.MapGet("/", ([AsParameters] PageRequest page, Guid? userId, string? module, string? kind, string? document, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListAuditLogs(page, new AuditFilter(userId, module, kind, document, from, to)), ct)).RequirePermission(Permissions.Audit.View);
        g.MapGet("/export", ([AsParameters] PageRequest page, Guid? userId, string? module, string? kind, string? document, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
            d.Query(new ExportAuditLogs(page, new AuditFilter(userId, module, kind, document, from, to)), ct)).RequirePermission(Permissions.Audit.View);
        g.MapGet("/actors", (IDispatcher d, CancellationToken ct) => d.Query(new ListAuditActors(), ct)).RequirePermission(Permissions.Audit.View);
        g.MapPost("/xlsx", (SheetRequest b, IDispatcher d, CancellationToken ct) => Sheet(b, d, ct)).RequirePermission(Permissions.Audit.View);

        // History tab of each record / document page: guarded by the permission to read that record, not by Audit.View.
        var history = api.MapGroup("/history").WithTags("Audit");
        foreach (var (segment, types, permission) in AuditRules.HistoryTargets)
        {
            history.MapGet($"/{segment}/{{id:guid}}", ([AsParameters] PageRequest page, Guid id, IDispatcher d, CancellationToken ct) =>
                d.Query(new GetEntityHistory(types, id, page), ct)).RequirePermission(permission);
        }
    }

    public static async Task<IResult> Sheet(SheetRequest b, IDispatcher d, CancellationToken ct)
    {
        var file = await d.Query(new RenderJournalSheet(b.Title, b.FileName, b.Headers, b.Rows), ct);
        return Results.File(file.Content, ReportFormat.ExcelContentType, file.FileName);
    }
}
