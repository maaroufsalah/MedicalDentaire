using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Mail;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain.Mail;

namespace MedicalDentaire.Api.Endpoints;

internal static class MailEndpoints
{
    public sealed record TestRequest(string To);
    public sealed record TemplatesRequest(IReadOnlyList<MailTemplateInput> Items);
    public sealed record SendRequest(MailLanguage Language, IReadOnlyList<string> To, IReadOnlyList<string>? Cc, string Subject, string Body, DateOnly? PeriodFrom, DateOnly? PeriodTo);

    /// <summary>Route slug → document type and the permission(s) that already let the user view that document (same as its PDF).</summary>
    private static readonly (string Slug, MailDocumentType Type, string[] View)[] Documents =
    [
        ("quote", MailDocumentType.Quote, [Permissions.Sales.View]),
        ("invoice", MailDocumentType.Invoice, [Permissions.Sales.View]),
        ("credit-note", MailDocumentType.CreditNote, [Permissions.Sales.View]),
        ("customer-statement", MailDocumentType.CustomerStatement, [Permissions.Partners.View, Permissions.Payments.View]),
        ("purchase-order", MailDocumentType.PurchaseOrder, [Permissions.Purchasing.View]),
    ];

    public static void MapMail(this IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/mail").WithTags("Mail");

        // Paramètres → E-mail.
        g.MapGet("/settings", (IDispatcher d, CancellationToken ct) => d.Query(new GetMailSettings(), ct)).RequirePermission(Permissions.Settings.View);
        g.MapPut("/settings", (SaveMailSettings b, IDispatcher d, CancellationToken ct) => d.Send(b, ct)).RequirePermission(Permissions.Settings.Manage);
        g.MapPost("/settings/test", async (TestRequest b, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new SendTestEmail(b.To), ct);
            return Results.NoContent();
        }).RequirePermission(Permissions.Settings.Manage);
        g.MapGet("/templates", (IDispatcher d, CancellationToken ct) => d.Query(new ListMailTemplates(), ct)).RequirePermission(Permissions.Settings.View);
        g.MapPut("/templates", (TemplatesRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveMailTemplates(b.Items), ct)).RequirePermission(Permissions.Settings.Manage);
        g.MapDelete("/templates/{key}/{language}", (string key, MailLanguage language, IDispatcher d, CancellationToken ct) =>
            d.Send(new ResetMailTemplate(key, language), ct)).RequirePermission(Permissions.Settings.Manage);

        // Whether send buttons are usable (sending enabled and configured).
        g.MapGet("/status", (IDispatcher d, CancellationToken ct) => d.Query(new GetMailStatus(), ct)).RequirePermission(Permissions.Mail.Send);

        // « Envoyer par e-mail » on each document type, and its sending history.
        foreach (var (slug, type, view) in Documents)
        {
            var draft = g.MapGet($"/documents/{slug}/{{id:guid}}/draft", (Guid id, MailLanguage? lang, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
                d.Query(new GetDocumentMailDraft(type, id, lang, from, to), ct)).RequirePermission(Permissions.Mail.Send);
            var send = g.MapPost($"/documents/{slug}/{{id:guid}}/send", (Guid id, SendRequest b, IDispatcher d, CancellationToken ct) =>
                d.Send(new SendDocumentMail(type, id, b.Language, b.To, b.Cc, b.Subject, b.Body, b.PeriodFrom, b.PeriodTo), ct)).RequirePermission(Permissions.Mail.Send);
            var history = g.MapGet($"/documents/{slug}/{{id:guid}}/history", (Guid id, IDispatcher d, CancellationToken ct) =>
                d.Query(new GetDocumentMailHistory(type, id), ct));
            foreach (var permission in view)
            {
                draft.RequirePermission(permission);
                send.RequirePermission(permission);
                history.RequirePermission(permission);
            }
        }

        // Ventes → Relances.
        var dunning = api.MapGroup("/sales/dunning").WithTags("Dunning");
        dunning.MapGet("/", ([AsParameters] PageRequest page, Guid? customerId, int? minDays, int? level, bool? onlySuggested, IDispatcher d, CancellationToken ct) =>
            d.Query(new GetDunningList(page, customerId, minDays, level, onlySuggested ?? false), ct)).RequirePermission(Permissions.Sales.Dunning);
        dunning.MapPost("/preview", (PreviewDunning b, IDispatcher d, CancellationToken ct) => d.Query(b, ct)).RequirePermission(Permissions.Sales.Dunning);
        dunning.MapPost("/send", (SendDunning b, IDispatcher d, CancellationToken ct) => d.Send(b, ct))
            .RequirePermission(Permissions.Sales.Dunning).RequirePermission(Permissions.Mail.Send);
        dunning.MapGet("/customers/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetCustomerDunningHistory(id), ct))
            .RequirePermission(Permissions.Sales.Dunning);
    }
}
