using System.Net.Mime;
using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Partners;
using MedicalDentaire.Application.Security;

namespace MedicalDentaire.Api.Endpoints;

internal static class DocumentEndpoints
{
    /// <summary>
    /// Route slug → printable type and the permission that already lets the user view that document.
    /// One route per type so each carries its own permission requirement.
    /// </summary>
    private static readonly (string Slug, PrintableType Type, string Permission)[] Printables =
    [
        ("quote", PrintableType.Quote, Permissions.Sales.View),
        ("sales-order", PrintableType.SalesOrder, Permissions.Sales.View),
        ("delivery-note", PrintableType.DeliveryNote, Permissions.Sales.View),
        ("invoice", PrintableType.Invoice, Permissions.Sales.View),
        ("credit-note", PrintableType.CreditNote, Permissions.Sales.View),
        ("purchase-order", PrintableType.PurchaseOrder, Permissions.Purchasing.View),
        ("goods-receipt", PrintableType.GoodsReceipt, Permissions.Purchasing.View),
        ("supplier-credit-note", PrintableType.SupplierCreditNote, Permissions.Purchasing.View),
        ("pos-ticket", PrintableType.PosTicket, Permissions.Cash.Pos),
        ("shipment", PrintableType.ShipmentSlip, Permissions.Deliveries.View),
    ];

    public static void MapDocuments(this IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/documents").WithTags("Documents");
        foreach (var (slug, type, permission) in Printables)
        {
            g.MapGet($"/{slug}/{{id:guid}}/pdf", async (Guid id, string? lang, decimal? tendered, HttpContext http, IDispatcher d, CancellationToken ct) =>
            {
                if (ParseLanguage(lang) is not { } language)
                {
                    return Results.Problem(statusCode: 400, detail: "lang must be fr, ar or ar-fr.", extensions: new Dictionary<string, object?> { ["code"] = "INVALID_LANGUAGE" });
                }

                var file = await d.Query(new GetDocumentPdf(type, id, language, type == PrintableType.PosTicket ? tendered : null), ct);

                // Inline so the browser's PDF viewer opens it; the file name still carries the document number.
                http.Response.Headers.ContentDisposition = new ContentDisposition { Inline = true, FileName = file.FileName }.ToString();
                return Results.Bytes(file.Content, "application/pdf");
            }).RequirePermission(permission);
        }

        foreach (var (slug, kind) in new[] { ("customer-statement", PartnerKind.Customer), ("supplier-statement", PartnerKind.Supplier) })
        {
            g.MapGet($"/{slug}/{{id:guid}}/pdf", async (Guid id, string? lang, DateOnly? from, DateOnly? to, HttpContext http, IDispatcher d, CancellationToken ct) =>
            {
                if (ParseLanguage(lang) is not { } language)
                {
                    return Results.Problem(statusCode: 400, detail: "lang must be fr, ar or ar-fr.", extensions: new Dictionary<string, object?> { ["code"] = "INVALID_LANGUAGE" });
                }

                var file = await d.Query(new GetStatementPdf(kind, id, from, to, language), ct);
                http.Response.Headers.ContentDisposition = new ContentDisposition { Inline = true, FileName = file.FileName }.ToString();
                return Results.Bytes(file.Content, "application/pdf");
            }).RequirePermission(Permissions.Partners.View).RequirePermission(Permissions.Payments.View);
        }
    }

    private static DocumentLanguage? ParseLanguage(string? lang) => lang?.ToLowerInvariant() switch
    {
        null or "" or "fr" => DocumentLanguage.Fr,
        "ar" => DocumentLanguage.Ar,
        "ar-fr" or "fr-ar" => DocumentLanguage.ArFr,
        _ => null,
    };
}
