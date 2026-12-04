using MedicalDentaire.Api.Authorization;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Payments;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Sales;

namespace MedicalDentaire.Api.Endpoints;

internal static class PaymentEndpoints
{
    public sealed record CancelRequest(string Reason);
    public sealed record AllocateRequest(IReadOnlyList<AllocationInput> Allocations);
    public sealed record OpenRequest(Guid CashRegisterId, decimal OpeningFloat);
    public sealed record MovementRequest(CashMovementType Type, decimal Amount, string Reason);
    public sealed record CloseRequest(decimal CountedAmount, string? Notes);

    public static void MapPayments(this IEndpointRouteBuilder api)
    {
        var p = api.MapGroup("/payments").WithTags("Payments");
        p.MapGet("/", ([AsParameters] PageRequest page, PaymentDirection? direction, PaymentMethod? method, DateOnly? from, DateOnly? to, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListPayments(page, direction, method, from, to), ct)).RequirePermission(Permissions.Payments.View);
        p.MapGet("/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetPayment(id), ct)).RequirePermission(Permissions.Payments.View);
        p.MapGet("/open-documents", (Guid? customerId, Guid? supplierId, IDispatcher d, CancellationToken ct) => d.Query(new ListOpenDocuments(customerId, supplierId), ct)).RequirePermission(Permissions.Payments.View);
        p.MapPost("/in", (RecordPayment b, IDispatcher d, CancellationToken ct) => d.Send(b with { Direction = PaymentDirection.In, WithoutStampDuty = false }, ct)).RequirePermission(Permissions.Payments.Collect);
        p.MapPost("/out", (RecordPayment b, IDispatcher d, CancellationToken ct) => d.Send(b with { Direction = PaymentDirection.Out }, ct)).RequirePermission(Permissions.Payments.Disburse);
        p.MapPost("/refunds", (RefundCustomer b, IDispatcher d, CancellationToken ct) => d.Send(b, ct)).RequirePermission(Permissions.Payments.Disburse);
        // Collect or Disburse is checked in the handler, from the direction of the payment.
        p.MapPost("/{id:guid}/cancel", (Guid id, CancelRequest b, IDispatcher d, CancellationToken ct) => d.Send(new CancelPayment(id, b.Reason), ct)).RequirePermission(Permissions.Payments.View);
        p.MapPost("/{id:guid}/allocate", (Guid id, AllocateRequest b, IDispatcher d, CancellationToken ct) => d.Send(new AllocatePayment(id, b.Allocations), ct)).RequirePermission(Permissions.Payments.View);

        var c = api.MapGroup("/cash").WithTags("Cash");
        c.MapGet("/registers", (IDispatcher d, CancellationToken ct) => d.Query(new ListCashRegisters(), ct)).RequirePermission(Permissions.Cash.View);
        c.MapPost("/registers", (CashRegisterDto b, IDispatcher d, CancellationToken ct) => d.Send(new SaveCashRegister(b with { Id = null }), ct)).RequirePermission(Permissions.Cash.ManageRegisters);
        c.MapPut("/registers/{id:guid}", (Guid id, CashRegisterDto b, IDispatcher d, CancellationToken ct) => d.Send(new SaveCashRegister(b with { Id = id }), ct)).RequirePermission(Permissions.Cash.ManageRegisters);
        c.MapGet("/sessions", ([AsParameters] PageRequest page, IDispatcher d, CancellationToken ct) => d.Query(new ListCashSessions(page), ct)).RequirePermission(Permissions.Cash.View);
        c.MapGet("/sessions/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetCashSession(id), ct)).RequirePermission(Permissions.Cash.View);
        c.MapPost("/sessions", (OpenRequest b, IDispatcher d, CancellationToken ct) => d.Send(new OpenCashSession(b.CashRegisterId, b.OpeningFloat), ct)).RequirePermission(Permissions.Cash.Operate);
        c.MapPost("/sessions/{id:guid}/movements", (Guid id, MovementRequest b, IDispatcher d, CancellationToken ct) => d.Send(new AddCashMovement(id, b.Type, b.Amount, b.Reason), ct)).RequirePermission(Permissions.Cash.Operate);
        c.MapPost("/sessions/{id:guid}/close", (Guid id, CloseRequest b, IDispatcher d, CancellationToken ct) => d.Send(new CloseCashSession(id, b.CountedAmount, b.Notes), ct)).RequirePermission(Permissions.Cash.Operate);
        c.MapPost("/pos", (PosSale b, IDispatcher d, CancellationToken ct) => d.Send(b, ct)).RequirePermission(Permissions.Cash.Pos);

        // Store POS: settings read by the till, product grid, ticket history, conversion and returns.
        c.MapGet("/pos/settings", (IDispatcher d, CancellationToken ct) => d.Query(new GetPosSettings(), ct)).RequirePermission(Permissions.Cash.Pos);
        c.MapGet("/pos/categories", (IDispatcher d, CancellationToken ct) => d.Query(new ListPosCategories(), ct)).RequirePermission(Permissions.Cash.Pos);
        c.MapGet("/pos/products", ([AsParameters] PageRequest page, Guid warehouseId, Guid? categoryId, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListPosProducts(page, warehouseId, categoryId), ct)).RequirePermission(Permissions.Cash.Pos);
        c.MapGet("/pos/products/{id:guid}/variants", (Guid id, Guid warehouseId, IDispatcher d, CancellationToken ct) => d.Query(new ListPosVariants(id, warehouseId), ct))
            .RequirePermission(Permissions.Cash.Pos);
        c.MapGet("/pos/tickets", ([AsParameters] PageRequest page, DateOnly? from, DateOnly? to, InvoiceKind? kind, Guid? customerId, IDispatcher d, CancellationToken ct) =>
            d.Query(new ListPosTickets(page, from, to, kind, customerId), ct)).RequirePermission(Permissions.Cash.Pos);
        c.MapGet("/pos/tickets/{id:guid}", (Guid id, IDispatcher d, CancellationToken ct) => d.Query(new GetPosTicket(id), ct)).RequirePermission(Permissions.Cash.Pos);
        c.MapGet("/pos/tickets/find", (string code, IDispatcher d, CancellationToken ct) => d.Query(new FindPosTicket(code), ct)).RequirePermission(Permissions.Cash.Pos);
        c.MapPost("/pos/tickets/{id:guid}/invoice", (Guid id, ConvertRequest b, IDispatcher d, CancellationToken ct) => d.Send(new ConvertTicketToInvoice(id, b.CustomerId), ct))
            .RequirePermission(Permissions.Cash.Pos);
        c.MapPost("/pos/returns", (PosReturn b, IDispatcher d, CancellationToken ct) => d.Send(b, ct)).RequirePermission(Permissions.Cash.PosReturn);

        var s = api.MapGroup("/settings/pos").WithTags("Settings");
        s.MapGet("/", (IDispatcher d, CancellationToken ct) => d.Query(new GetPosSettings(), ct)).RequirePermission(Permissions.Settings.View);
        s.MapPut("/", (SavePosSettings b, IDispatcher d, CancellationToken ct) => d.Send(b, ct)).RequirePermission(Permissions.Settings.Manage);
    }

    public sealed record ConvertRequest(Guid? CustomerId);
}
