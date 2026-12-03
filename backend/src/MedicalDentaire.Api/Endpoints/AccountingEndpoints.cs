using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Accounting;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Partners;
using MedicalDentaire.Application.Security;

namespace MedicalDentaire.Api.Endpoints;

internal static class AccountingEndpoints
{
    public sealed record CloseRequest(DateOnly Through, string? Reason);
    public sealed record ReopenRequest(DateOnly From, string Reason);
    public sealed record MappingsRequest(IReadOnlyList<AccountMappingInput> Items);

    private static IResult File(DocumentFile file, string contentType = ReportFormat.ExcelContentType) => Results.File(file.Content, contentType, file.FileName);

    public static void MapAccounting(this IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/accounting").WithTags("Accounting");

        // Settings (Paramètres → Comptabilité et conformité).
        g.MapGet("/settings", (IDispatcher d, CancellationToken ct) => d.Query(new GetAccountingSettings(), ct)).RequirePermission(Permissions.Settings.View);
        g.MapPut("/settings", (SaveAccountingSettings b, IDispatcher d, CancellationToken ct) => d.Send(b, ct)).RequirePermission(Permissions.Settings.Manage);
        g.MapGet("/accounts", (IDispatcher d, CancellationToken ct) => d.Query(new ListAccountMappings(), ct)).RequirePermission(Permissions.Settings.View);
        g.MapPut("/accounts", (MappingsRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveAccountMappings(b.Items), ct)).RequirePermission(Permissions.Settings.Manage);

        // The payment screen and the POS preview the stamp duty.
        g.MapGet("/stamp-duty-rule", (IDispatcher d, CancellationToken ct) => d.Query(new GetStampDutyRule(), ct)).RequirePermission(Permissions.Payments.View);

        // Period close.
        g.MapGet("/period", (IDispatcher d, CancellationToken ct) => d.Query(new GetPeriodStatus(), ct)).RequirePermission(Permissions.Settings.View);
        g.MapPost("/period/close", (CloseRequest b, IDispatcher d, CancellationToken ct) => d.Send(new ClosePeriod(b.Through, b.Reason), ct)).RequirePermission(Permissions.Accounting.ClosePeriod);
        g.MapPost("/period/reopen", (ReopenRequest b, IDispatcher d, CancellationToken ct) => d.Send(new ReopenPeriod(b.From, b.Reason), ct)).RequirePermission(Permissions.Settings.ReopenPeriod);

        // Compliance reports.
        g.MapGet("/stamp-duty", ([AsParameters] PageRequest page, int year, int month, IDispatcher d, CancellationToken ct) =>
            d.Query(new GetStampDutyReport(year, month, page), ct)).RequirePermission(Permissions.Accounting.View);
        g.MapGet("/stamp-duty/xlsx", async (int year, int month, IDispatcher d, CancellationToken ct) =>
            File(await d.Query(new ExportStampDutyReport(year, month), ct))).RequirePermission(Permissions.Accounting.View);

        g.MapGet("/aged-balance", ([AsParameters] PageRequest page, PartnerKind kind, DateOnly? asOf, IDispatcher d, CancellationToken ct) =>
            d.Query(new GetAgedBalance(kind, asOf, page), ct)).RequirePermission(Permissions.Accounting.View);
        g.MapGet("/aged-balance/xlsx", async (PartnerKind kind, DateOnly? asOf, IDispatcher d, CancellationToken ct) =>
            File(await d.Query(new ExportAgedBalance(kind, asOf), ct))).RequirePermission(Permissions.Accounting.View);

        g.MapGet("/late-payments", ([AsParameters] PageRequest page, int year, int quarter, IDispatcher d, CancellationToken ct) =>
            d.Query(new GetLatePayments(year, quarter, page), ct)).RequirePermission(Permissions.Accounting.View);
        g.MapGet("/late-payments/xlsx", async (int year, int quarter, IDispatcher d, CancellationToken ct) =>
            File(await d.Query(new ExportLatePayments(year, quarter), ct))).RequirePermission(Permissions.Accounting.View);

        g.MapGet("/vat", ([AsParameters] PageRequest page, VatSide side, DateOnly from, DateOnly to, IDispatcher d, CancellationToken ct) =>
            d.Query(new GetVatJournal(side, from, to, page), ct)).RequirePermission(Permissions.Accounting.View);
        g.MapGet("/vat/xlsx", async (VatSide side, DateOnly from, DateOnly to, IDispatcher d, CancellationToken ct) =>
            File(await d.Query(new ExportVatJournal(side, from, to), ct))).RequirePermission(Permissions.Accounting.View);

        // Journals and accounting entries.
        g.MapGet("/entries", ([AsParameters] PageRequest page, JournalKind? journal, DateOnly from, DateOnly to, IDispatcher d, CancellationToken ct) =>
            d.Query(new GetJournalEntries(journal, from, to, page), ct)).RequirePermission(Permissions.Accounting.View);
        g.MapGet("/entries/export", async (JournalKind? journal, DateOnly from, DateOnly to, EntryExportFormat? format, IDispatcher d, CancellationToken ct) =>
        {
            var file = await d.Query(new ExportEntries(journal, from, to, format ?? EntryExportFormat.Xlsx), ct);
            return File(file, format == EntryExportFormat.Csv ? "text/csv; charset=utf-8" : ReportFormat.ExcelContentType);
        }).RequirePermission(Permissions.Accounting.View);
    }
}
