using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Purchasing;
using MedicalDentaire.Application.Sales;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain.Sales;

namespace MedicalDentaire.Api.Endpoints;

internal static class SalesEndpoints
{
    public sealed record QuoteRequest(Guid CustomerId, DateOnly DocumentDate, DateOnly? ValidUntil, string? Notes, IReadOnlyList<LineInput> Lines);
    public sealed record QuoteStatusRequest(QuoteStatus Status);
    public sealed record ConvertRequest(Guid WarehouseId);
    public sealed record OrderRequest(Guid CustomerId, Guid WarehouseId, DateOnly DocumentDate, string? Notes, IReadOnlyList<LineInput> Lines);
    public sealed record DeliveryRequest(DateOnly DeliveryDate, string? Notes, IReadOnlyList<DeliveryLineInput> Lines);
    public sealed record PickRequest(Guid VariantId, string? LotNumber, string? Serial);
    public sealed record InvoiceRequest(Guid CustomerId, DateOnly DocumentDate, DateOnly? DueDate, string? Notes, IReadOnlyList<LineInput> Lines);
    public sealed record FromDeliveriesRequest(IReadOnlyList<Guid> DeliveryIds);
    public sealed record AllocateRequest(IReadOnlyList<CreditAllocationInput> Allocations);

    public static void MapSales(this IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/sales").WithTags("Sales");
        g.MapGet("/price", (Guid customerId, Guid variantId, decimal? quantity, IDispatcher d, CancellationToken ct) => d.Query(new GetCustomerPrice(customerId, variantId, quantity ?? 1), ct)).RequirePermission(Permissions.Sales.View);

        g.MapGet("/quotes", ([AsParameters] PageRequest page, QuoteStatus? status, Guid? customerId, IDispatcher d, CancellationToken ct) => d.Query(new ListQuotes(page, status, customerId), ct)).RequirePermission(Permissions.Sales.View);
        g.MapGet("/quotes/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetQuote(id), ct)).RequirePermission(Permissions.Sales.View);
        g.MapPost("/quotes", (QuoteRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveQuote(null, b.CustomerId, b.DocumentDate, b.ValidUntil, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Sales.ManageQuotes);
        g.MapPut("/quotes/{id:guid}", (Guid id, QuoteRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveQuote(id, b.CustomerId, b.DocumentDate, b.ValidUntil, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Sales.ManageQuotes);
        g.MapPost("/quotes/{id:guid}/status", (Guid id, QuoteStatusRequest b, IDispatcher d, CancellationToken ct) => d.Send(new ChangeQuoteStatus(id, b.Status), ct)).RequirePermission(Permissions.Sales.ManageQuotes);
        g.MapPost("/quotes/{id:guid}/convert", (Guid id, ConvertRequest b, IDispatcher d, CancellationToken ct) => d.Send(new ConvertQuoteToOrder(id, b.WarehouseId), ct)).RequirePermission(Permissions.Sales.ManageOrders);

        g.MapGet("/orders", ([AsParameters] PageRequest page, SalesOrderStatus? status, Guid? customerId, SalesChannel? channel, IDispatcher d, CancellationToken ct) => d.Query(new ListSalesOrders(page, status, customerId, channel), ct)).RequirePermission(Permissions.Sales.View);
        g.MapGet("/orders/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetSalesOrder(id), ct)).RequirePermission(Permissions.Sales.View);
        g.MapPost("/orders", (OrderRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveSalesOrder(null, b.CustomerId, b.WarehouseId, b.DocumentDate, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Sales.ManageOrders);
        g.MapPut("/orders/{id:guid}", (Guid id, OrderRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveSalesOrder(id, b.CustomerId, b.WarehouseId, b.DocumentDate, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Sales.ManageOrders);
        g.MapPost("/orders/{id:guid}/confirm", async (Guid id, HttpRequest req, IDispatcher d, CancellationToken ct) => await d.Send(new ConfirmSalesOrder(id, await CreditOverride.ReadAsync(req, ct)), ct)).RequirePermission(Permissions.Sales.ManageOrders);
        g.MapPost("/orders/{id:guid}/cancel", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new CancelSalesOrder(id), ct)).RequirePermission(Permissions.Sales.ManageOrders);
        g.MapPost("/orders/{id:guid}/close", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new CloseSalesOrder(id), ct)).RequirePermission(Permissions.Sales.ManageOrders);

        g.MapGet("/deliveries", ([AsParameters] PageRequest page, DeliveryStatus? status, Guid? customerId, IDispatcher d, CancellationToken ct) => d.Query(new ListDeliveries(page, status, customerId), ct)).RequirePermission(Permissions.Sales.View);
        g.MapGet("/deliveries/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetDelivery(id), ct)).RequirePermission(Permissions.Sales.View);
        g.MapPost("/orders/{id:guid}/deliveries", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new CreateDelivery(id), ct)).RequirePermission(Permissions.Sales.Deliver);
        g.MapPut("/deliveries/{id:guid}", (Guid id, DeliveryRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveDelivery(id, b.DeliveryDate, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Sales.Deliver);
        g.MapPost("/deliveries/{id:guid}/pick", (Guid id, PickRequest b, IDispatcher d, CancellationToken ct) => d.Send(new PickDelivery(id, b.VariantId, b.LotNumber, b.Serial), ct)).RequirePermission(Permissions.Sales.Deliver);
        g.MapPost("/deliveries/{id:guid}/validate", async (Guid id, HttpRequest req, IDispatcher d, CancellationToken ct) =>
            await d.Send(new ValidateDelivery(id, CreditOverrideReason: await CreditOverride.ReadAsync(req, ct)), ct)).RequirePermission(Permissions.Sales.Deliver);
        g.MapPost("/deliveries/{id:guid}/cancel", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new CancelDelivery(id), ct)).RequirePermission(Permissions.Sales.Deliver);

        g.MapGet("/invoices", ([AsParameters] PageRequest page, InvoiceStatus? status, Guid? customerId, bool? overdue, InvoiceKind? kind, IDispatcher d, CancellationToken ct) => d.Query(new ListInvoices(page, status, customerId, overdue, kind), ct)).RequirePermission(Permissions.Sales.View);
        g.MapGet("/invoices/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetInvoice(id), ct)).RequirePermission(Permissions.Sales.View);
        g.MapPost("/invoices/from-deliveries", (FromDeliveriesRequest b, IDispatcher d, CancellationToken ct) => d.Send(new CreateInvoiceFromDeliveries(b.DeliveryIds), ct)).RequirePermission(Permissions.Sales.Invoice);
        g.MapPost("/invoices", (InvoiceRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveInvoice(null, b.CustomerId, b.DocumentDate, b.DueDate, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Sales.Invoice);
        g.MapPut("/invoices/{id:guid}", (Guid id, InvoiceRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveInvoice(id, b.CustomerId, b.DocumentDate, b.DueDate, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Sales.Invoice);
        g.MapPost("/invoices/{id:guid}/issue", async (Guid id, HttpRequest req, IDispatcher d, CancellationToken ct) => await d.Send(new IssueInvoice(id, await CreditOverride.ReadAsync(req, ct)), ct)).RequirePermission(Permissions.Sales.Invoice);
        g.MapDelete("/invoices/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new DeleteDraftInvoice(id), ct)).RequirePermission(Permissions.Sales.Invoice);

        g.MapGet("/credit-notes", ([AsParameters] PageRequest page, CreditNoteStatus? status, Guid? customerId, IDispatcher d, CancellationToken ct) => d.Query(new ListCreditNotes(page, status, customerId), ct)).RequirePermission(Permissions.Sales.View);
        g.MapGet("/credit-notes/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetCreditNote(id), ct)).RequirePermission(Permissions.Sales.View);
        g.MapPost("/credit-notes", (CreateCreditNote b, IDispatcher d, CancellationToken ct) => d.Send(b, ct)).RequirePermission(Permissions.Sales.CreditNote);
        g.MapPost("/credit-notes/{id:guid}/issue", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new IssueCreditNote(id), ct)).RequirePermission(Permissions.Sales.ValidateCreditNote);
        g.MapPost("/credit-notes/{id:guid}/allocate", (Guid id, AllocateRequest b, IDispatcher d, CancellationToken ct) => d.Send(new AllocateCreditNote(id, b.Allocations), ct)).RequirePermission(Permissions.Sales.ValidateCreditNote);

        g.MapGet("/customers/{id:guid}/credit", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetCustomerCredit(id), ct)).RequirePermission(Permissions.Sales.View);
    }
}
