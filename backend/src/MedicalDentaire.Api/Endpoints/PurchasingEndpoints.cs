using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Purchasing;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain.Purchasing;

namespace MedicalDentaire.Api.Endpoints;

internal static class PurchasingEndpoints
{
    public sealed record OrderRequest(Guid SupplierId, Guid WarehouseId, DateOnly DocumentDate, DateOnly? ExpectedDate, string? Notes, IReadOnlyList<LineInput> Lines);
    public sealed record StatusRequest(PurchaseOrderStatus Status);
    public sealed record ScanRequest(Guid VariantId, decimal? Quantity, string? LotNumber, DateOnly? ExpiryDate, string? Serial, Guid? LocationId);
    public sealed record LineRequest(decimal ReceivedQuantity, decimal RejectedQuantity, string? LotNumber, DateOnly? ExpiryDate, Guid LocationId, DiscrepancyType DiscrepancyType,
        string? DiscrepancyReason, Guid? PhotoFileId, IReadOnlyList<string>? Serials, decimal UnitCost);
    public sealed record HeaderRequest(DateOnly ReceiptDate, string? SupplierDeliveryRef, string? Notes);
    public sealed record InvoiceRequest(Guid SupplierId, string? SupplierReference, DateOnly DocumentDate, DateOnly? DueDate, string? Notes, IReadOnlyList<LineInput> Lines);
    public sealed record FromReceiptsRequest(IReadOnlyList<Guid> ReceiptIds);
    public sealed record CreditNoteRequest(Guid SupplierId, SupplierCreditNoteType Type, DateOnly DocumentDate, string? SupplierReference, string Reason, Guid? SupplierInvoiceId, string? Notes,
        IReadOnlyList<SupplierCreditLineInput> Lines);
    public sealed record FromReturnRequest(Guid SupplierReturnId);
    public sealed record FromInvoiceRequest(Guid SupplierInvoiceId);
    public sealed record AllocateRequest(IReadOnlyList<CreditAllocationInput> Allocations);

    public static void MapPurchasing(this IEndpointRouteBuilder api)
    {
        var g = api.MapGroup("/purchasing").WithTags("Purchasing");

        g.MapGet("/orders", ([AsParameters] PageRequest page, PurchaseOrderStatus? status, Guid? supplierId, IDispatcher d, CancellationToken ct) => d.Query(new ListPurchaseOrders(page, status, supplierId), ct)).RequirePermission(Permissions.Purchasing.View);
        g.MapGet("/orders/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetPurchaseOrder(id), ct)).RequirePermission(Permissions.Purchasing.View);
        g.MapPost("/orders", (OrderRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SavePurchaseOrder(null, b.SupplierId, b.WarehouseId, b.DocumentDate, b.ExpectedDate, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Purchasing.ManageOrders);
        g.MapPut("/orders/{id:guid}", (Guid id, OrderRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SavePurchaseOrder(id, b.SupplierId, b.WarehouseId, b.DocumentDate, b.ExpectedDate, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Purchasing.ManageOrders);
        g.MapPost("/orders/{id:guid}/status", (Guid id, StatusRequest b, IDispatcher d, CancellationToken ct) => d.Send(new ChangePurchaseOrderStatus(id, b.Status), ct)).RequirePermission(Permissions.Purchasing.ManageOrders);

        g.MapGet("/receipts", ([AsParameters] PageRequest page, ReceiptStatus? status, Guid? supplierId, Guid? purchaseOrderId, bool? toInvoice, IDispatcher d, CancellationToken ct) => d.Query(new ListReceipts(page, status, supplierId, purchaseOrderId, toInvoice ?? false), ct)).RequirePermission(Permissions.Purchasing.View);
        g.MapGet("/receipts/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetReceipt(id), ct)).RequirePermission(Permissions.Purchasing.View);
        g.MapPost("/receipts", (CreateReceipt b, IDispatcher d, CancellationToken ct) => d.Send(b, ct)).RequirePermission(Permissions.Purchasing.Receive);
        g.MapPut("/receipts/{id:guid}", (Guid id, HeaderRequest b, IDispatcher d, CancellationToken ct) => d.Send(new UpdateReceiptHeader(id, b.ReceiptDate, b.SupplierDeliveryRef, b.Notes), ct)).RequirePermission(Permissions.Purchasing.Receive);
        g.MapPost("/receipts/{id:guid}/scan", (Guid id, ScanRequest b, IDispatcher d, CancellationToken ct) => d.Send(new ScanReceipt(id, b.VariantId, b.Quantity ?? 1, b.LotNumber, b.ExpiryDate, b.Serial, b.LocationId), ct)).RequirePermission(Permissions.Purchasing.Receive);
        g.MapPut("/receipts/{id:guid}/lines/{lineId:guid}", (Guid id, Guid lineId, LineRequest b, IDispatcher d, CancellationToken ct) =>
            d.Send(new UpdateReceiptLine(id, lineId, b.ReceivedQuantity, b.RejectedQuantity, b.LotNumber, b.ExpiryDate, b.LocationId, b.DiscrepancyType, b.DiscrepancyReason, b.PhotoFileId, b.Serials ?? [], b.UnitCost), ct)).RequirePermission(Permissions.Purchasing.Receive);
        g.MapDelete("/receipts/{id:guid}/lines/{lineId:guid}", (Guid id, Guid lineId, IDispatcher d, CancellationToken ct) => d.Send(new DeleteReceiptLine(id, lineId), ct)).RequirePermission(Permissions.Purchasing.Receive);
        g.MapPost("/receipts/{id:guid}/validate", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new ValidateReceipt(id), ct)).RequirePermission(Permissions.Purchasing.ValidateReceipt);
        g.MapPost("/receipts/{id:guid}/cancel", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new CancelReceipt(id), ct)).RequirePermission(Permissions.Purchasing.Receive);

        g.MapGet("/invoices", ([AsParameters] PageRequest page, SupplierInvoiceStatus? status, Guid? supplierId, IDispatcher d, CancellationToken ct) => d.Query(new ListSupplierInvoices(page, status, supplierId), ct)).RequirePermission(Permissions.Purchasing.View);
        g.MapGet("/invoices/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetSupplierInvoice(id), ct)).RequirePermission(Permissions.Purchasing.View);
        g.MapPost("/invoices/from-receipts", (FromReceiptsRequest b, IDispatcher d, CancellationToken ct) => d.Send(new CreateSupplierInvoiceFromReceipts(b.ReceiptIds), ct)).RequirePermission(Permissions.Purchasing.ManageInvoices);
        g.MapPost("/invoices", (InvoiceRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveSupplierInvoice(null, b.SupplierId, b.SupplierReference, b.DocumentDate, b.DueDate, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Purchasing.ManageInvoices);
        g.MapPut("/invoices/{id:guid}", (Guid id, InvoiceRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveSupplierInvoice(id, b.SupplierId, b.SupplierReference, b.DocumentDate, b.DueDate, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Purchasing.ManageInvoices);
        g.MapPost("/invoices/{id:guid}/validate", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new ValidateSupplierInvoice(id), ct)).RequirePermission(Permissions.Purchasing.ManageInvoices);

        g.MapGet("/returns", ([AsParameters] PageRequest page, IDispatcher d, CancellationToken ct) => d.Query(new ListSupplierReturns(page), ct)).RequirePermission(Permissions.Purchasing.View);
        g.MapGet("/returns/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetSupplierReturn(id), ct)).RequirePermission(Permissions.Purchasing.View);
        g.MapPost("/returns", (CreateSupplierReturn b, IDispatcher d, CancellationToken ct) => d.Send(b, ct)).RequirePermission(Permissions.Purchasing.ManageReturns);
        g.MapPost("/returns/{id:guid}/validate", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new ValidateSupplierReturn(id), ct)).RequirePermission(Permissions.Purchasing.ManageReturns);

        g.MapGet("/credit-notes", ([AsParameters] PageRequest page, SupplierCreditNoteStatus? status, Guid? supplierId, IDispatcher d, CancellationToken ct) => d.Query(new ListSupplierCreditNotes(page, status, supplierId), ct)).RequirePermission(Permissions.Purchasing.View);
        g.MapGet("/credit-notes/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetSupplierCreditNote(id), ct)).RequirePermission(Permissions.Purchasing.View);
        g.MapPost("/credit-notes", (CreditNoteRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveSupplierCreditNote(null, b.SupplierId, b.Type, b.DocumentDate, b.SupplierReference, b.Reason, b.SupplierInvoiceId, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Purchasing.ManageInvoices);
        g.MapPut("/credit-notes/{id:guid}", (Guid id, CreditNoteRequest b, IDispatcher d, CancellationToken ct) => d.Send(new SaveSupplierCreditNote(id, b.SupplierId, b.Type, b.DocumentDate, b.SupplierReference, b.Reason, b.SupplierInvoiceId, b.Notes, b.Lines), ct)).RequirePermission(Permissions.Purchasing.ManageInvoices);
        g.MapPost("/credit-notes/from-return", (FromReturnRequest b, IDispatcher d, CancellationToken ct) => d.Send(new CreateSupplierCreditNoteFromReturn(b.SupplierReturnId), ct)).RequirePermission(Permissions.Purchasing.ManageInvoices);
        g.MapPost("/credit-notes/from-invoice", (FromInvoiceRequest b, IDispatcher d, CancellationToken ct) => d.Send(new CreateSupplierCreditNoteFromInvoice(b.SupplierInvoiceId), ct)).RequirePermission(Permissions.Purchasing.ManageInvoices);
        g.MapPost("/credit-notes/{id:guid}/validate", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new ValidateSupplierCreditNote(id), ct)).RequirePermission(Permissions.Purchasing.ManageInvoices);
        g.MapPost("/credit-notes/{id:guid}/cancel", (Guid id, IDispatcher d, CancellationToken ct) => d.Send(new CancelSupplierCreditNote(id), ct)).RequirePermission(Permissions.Purchasing.ManageInvoices);
        g.MapPost("/credit-notes/{id:guid}/allocate", (Guid id, AllocateRequest b, IDispatcher d, CancellationToken ct) => d.Send(new AllocateSupplierCreditNote(id, b.Allocations), ct)).RequirePermission(Permissions.Purchasing.ManageInvoices);

        g.MapGet("/price-variances", ([AsParameters] PageRequest page, Guid? supplierInvoiceId, Guid? supplierCreditNoteId, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListPriceVariances(page, supplierInvoiceId, supplierCreditNoteId, from, to), ct)).RequirePermission(Permissions.Purchasing.View);
    }
}
