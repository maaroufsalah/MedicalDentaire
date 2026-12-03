using System.Net.Mime;
using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Deliveries;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain.Deliveries;
using MedicalDentaire.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Api.Endpoints;

internal static class DeliveryEndpoints
{
    public sealed record CreateShipmentRequest(IReadOnlyList<Guid> DeliveryNoteIds, ShipmentInput Shipment);
    public sealed record StatusRequest(ShipmentStatus Status, string? Note);
    public sealed record NoteRequest(string? Note);
    public sealed record DeliverRequest(string? ReceiverName, Guid? SignatureFileId, Guid? PhotoFileId, decimal? CollectedAmount, PaymentMethod? CollectedMethod,
        string? CollectedReference, string? Note);
    public sealed record ReorderRequest(IReadOnlyList<Guid> ShipmentIds);
    public sealed record SettingsRequest(Guid? FeeVariantId);
    public sealed record RemittanceRequest(DateOnly DocumentDate, Guid? CashSessionId, string? Reference, string? Notes, IReadOnlyList<RemittanceLineInput> Lines);

    public static void MapDeliveries(this IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/deliveries").WithTags("Deliveries");

        g.MapGet("/shipments", ([AsParameters] PageRequest page, ShipmentStatus? status, DateOnly? from, DateOnly? to, Guid? customerId, Guid? driverId, Guid? carrierId,
                bool? late, bool? codPending, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListShipments(page, status, from, to, customerId, driverId, carrierId, late, codPending), ct)).RequirePermission(Permissions.Deliveries.View);
        g.MapGet("/shipments/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetShipment(id), ct)).RequirePermission(Permissions.Deliveries.View);
        g.MapGet("/shippable-notes", ([AsParameters] PageRequest page, Guid? customerId, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListShippableDeliveryNotes(page, customerId), ct)).RequirePermission(Permissions.Deliveries.View);
        g.MapGet("/prefill", (Guid[] deliveryNoteIds, IDispatcher d, CancellationToken ct) => d.Query(new GetShipmentPrefill(deliveryNoteIds), ct)).RequirePermission(Permissions.Deliveries.Manage);
        g.MapGet("/drivers", (IDispatcher d, CancellationToken ct) => d.Query(new ListDrivers(), ct)).RequirePermission(Permissions.Deliveries.View);
        g.MapPost("/shipments", (CreateShipmentRequest b, IDispatcher d, CancellationToken ct) => d.Send(new CreateShipment(b.DeliveryNoteIds, b.Shipment), ct))
            .RequirePermission(Permissions.Deliveries.Manage);
        g.MapPut("/shipments/{id:guid}", (Guid id, ShipmentInput b, IDispatcher d, CancellationToken ct) => d.Send(new UpdateShipment(id, b), ct)).RequirePermission(Permissions.Deliveries.Manage);
        g.MapPost("/shipments/{id:guid}/status", (Guid id, StatusRequest b, IDispatcher d, CancellationToken ct) => d.Send(new ChangeShipmentStatus(id, b.Status, b.Note), ct))
            .RequirePermission(Permissions.Deliveries.Manage);
        g.MapPost("/shipments/{id:guid}/deliver", (Guid id, DeliverRequest b, IDispatcher d, CancellationToken ct) =>
            d.Send(new DeliverShipment(id, b.ReceiverName, b.SignatureFileId, b.PhotoFileId, b.CollectedAmount, b.CollectedMethod, b.CollectedReference, b.Note), ct))
            .RequirePermission(Permissions.Deliveries.Manage);
        g.MapPost("/shipments/{id:guid}/return", (Guid id, NoteRequest b, IDispatcher d, CancellationToken ct) => d.Send(new ReturnShipment(id, b.Note), ct))
            .RequirePermission(Permissions.Deliveries.Manage).RequirePermission(Permissions.Sales.Deliver);
        g.MapPost("/shipments/{id:guid}/invoice-fee", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new InvoiceShipmentFee(id), ct))
            .RequirePermission(Permissions.Deliveries.Manage).RequirePermission(Permissions.Sales.Invoice);
        g.MapPost("/shipments/{id:guid}/tracking", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new RefreshShipmentTracking(id), ct)).RequirePermission(Permissions.Deliveries.Manage);
        g.MapPost("/route/reorder", (ReorderRequest b, IDispatcher d, CancellationToken ct) => d.Send(new ReorderRoute(b.ShipmentIds), ct)).RequirePermission(Permissions.Deliveries.Manage);
        g.MapGet("/route-sheet/pdf", async (DateOnly date, Guid driverId, string? lang, HttpContext http, IDispatcher d, CancellationToken ct) =>
            await RouteSheet(new GetRouteSheetPdf(date, driverId, DocumentLanguage.Fr), lang, http, d, ct)).RequirePermission(Permissions.Deliveries.View);

        // Driver screens (« Ma tournée »): only the caller's own shipments, checked in the handlers.
        g.MapGet("/my-route", (DateOnly? date, IDispatcher d, CancellationToken ct) => d.Query(new GetMyRoute(date), ct)).RequirePermission(Permissions.Deliveries.Drive);
        g.MapGet("/my-route/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetShipment(id, AsDriver: true), ct)).RequirePermission(Permissions.Deliveries.Drive);
        g.MapPost("/my-route/{id:guid}/start", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new ChangeShipmentStatus(id, ShipmentStatus.InTransit, null, AsDriver: true), ct))
            .RequirePermission(Permissions.Deliveries.Drive);
        g.MapPost("/my-route/{id:guid}/fail", (Guid id, NoteRequest b, IDispatcher d, CancellationToken ct) => d.Send(new ChangeShipmentStatus(id, ShipmentStatus.Failed, b.Note, AsDriver: true), ct))
            .RequirePermission(Permissions.Deliveries.Drive);
        g.MapPost("/my-route/{id:guid}/deliver", (Guid id, DeliverRequest b, IDispatcher d, CancellationToken ct) =>
            d.Send(new DeliverShipment(id, b.ReceiverName, b.SignatureFileId, b.PhotoFileId, b.CollectedAmount, b.CollectedMethod, b.CollectedReference, b.Note, AsDriver: true), ct))
            .RequirePermission(Permissions.Deliveries.Drive);
        g.MapGet("/my-route/pdf", async (DateOnly? date, string? lang, HttpContext http, IDispatcher d, CancellationToken ct) =>
            await RouteSheet(new GetRouteSheetPdf(date ?? DateOnly.FromDateTime(DateTime.UtcNow), null, DocumentLanguage.Fr, AsDriver: true), lang, http, d, ct))
            .RequirePermission(Permissions.Deliveries.Drive);

        g.MapGet("/carriers", ([AsParameters] PageRequest page, bool? activeOnly, IDispatcher d, CancellationToken ct) => d.Query(new ListCarriers(page, activeOnly), ct))
            .RequirePermission(Permissions.Deliveries.View);
        g.MapGet("/carrier-adapters", (IDispatcher d, CancellationToken ct) => d.Query(new ListCarrierAdapters(), ct)).RequirePermission(Permissions.Deliveries.View);
        g.MapPost("/carriers", (CarrierInput b, IDispatcher d, CancellationToken ct) => d.Send(new SaveCarrier(null, b), ct)).RequirePermission(Permissions.Deliveries.Manage);
        g.MapPut("/carriers/{id:guid}", (Guid id, CarrierInput b, IDispatcher d, CancellationToken ct) => d.Send(new SaveCarrier(id, b), ct)).RequirePermission(Permissions.Deliveries.Manage);
        g.MapDelete("/carriers/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new DeleteCarrier(id), ct)).RequirePermission(Permissions.Deliveries.Manage);
        g.MapGet("/settings", (IDispatcher d, CancellationToken ct) => d.Query(new GetDeliverySettings(), ct)).RequirePermission(Permissions.Deliveries.View);
        g.MapPut("/settings", (SettingsRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveDeliverySettings(b.FeeVariantId), ct)).RequirePermission(Permissions.Deliveries.Manage);

        g.MapGet("/remittances", ([AsParameters] PageRequest page, CodRemittanceStatus? status, Guid? driverId, Guid? carrierId, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListRemittances(page, status, driverId, carrierId), ct)).RequirePermission(Permissions.Deliveries.View);
        g.MapGet("/remittances/pending", (IDispatcher d, CancellationToken ct) => d.Query(new ListPendingRemittances(), ct)).RequirePermission(Permissions.Deliveries.View);
        g.MapGet("/remittances/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetRemittance(id), ct)).RequirePermission(Permissions.Deliveries.View);
        g.MapPost("/remittances", (CreateRemittance b, IDispatcher d, CancellationToken ct) => d.Send(b, ct)).RequirePermission(Permissions.Deliveries.Remit);
        g.MapPut("/remittances/{id:guid}", (Guid id, RemittanceRequest b, IDispatcher d, CancellationToken ct) =>
            d.Send(new SaveRemittance(id, b.DocumentDate, b.CashSessionId, b.Reference, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Deliveries.Remit);
        g.MapPost("/remittances/{id:guid}/validate", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new ValidateRemittance(id), ct))
            .RequirePermission(Permissions.Deliveries.Remit).RequirePermission(Permissions.Payments.Collect);
        g.MapPost("/remittances/{id:guid}/cancel", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new CancelRemittance(id), ct)).RequirePermission(Permissions.Deliveries.Remit);

        // Open cash sessions the remitted cash can go into (the remittance screen does not require Cash.View).
        g.MapGet("/cash-sessions", async (IAppDbContext db, CancellationToken ct) =>
            await db.CashSessions.AsNoTracking().Where(s => s.Status == CashSessionStatus.Open).OrderBy(s => s.Number)
                .Select(s => new Option(s.Id, s.CashRegister!.Name + " — " + s.Number, s.Number)).ToListAsync(ct)).RequirePermission(Permissions.Deliveries.Remit);
    }

    private static async Task<IResult> RouteSheet(GetRouteSheetPdf query, string? lang, HttpContext http, IDispatcher d, CancellationToken ct)
    {
        DocumentLanguage? language = lang?.ToLowerInvariant() switch
        {
            null or "" or "fr" => DocumentLanguage.Fr,
            "ar" => DocumentLanguage.Ar,
            "ar-fr" or "fr-ar" => DocumentLanguage.ArFr,
            _ => null,
        };
        if (language is null)
        {
            return Results.Problem(statusCode: 400, detail: "lang must be fr, ar or ar-fr.", extensions: new Dictionary<string, object?> { ["code"] = "INVALID_LANGUAGE" });
        }

        var file = await d.Query(query with { Language = language.Value }, ct);
        http.Response.Headers.ContentDisposition = new ContentDisposition { Inline = true, FileName = file.FileName }.ToString();
        return Results.Bytes(file.Content, "application/pdf");
    }
}
