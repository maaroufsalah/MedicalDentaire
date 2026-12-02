using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Purchasing;
using MedicalDentaire.Application.Sales;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Partners;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Payments;

public sealed record CashRegisterDto(Guid? Id, string Code, string Name, Guid WarehouseId, bool IsActive, Guid? OpenSessionId);

public sealed record CashMovementDto(Guid Id, CashMovementType Type, decimal Amount, string? Reason, DateTime At, string? UserName);

public sealed record CashSessionDto(Guid Id, string Number, Guid CashRegisterId, string RegisterName, Guid WarehouseId, string OpenedByName, DateTime OpenedAt, decimal OpeningFloat,
    DateTime? ClosedAt, decimal ExpectedAmount, decimal? CountedAmount, decimal? Difference, CashSessionStatus Status, IReadOnlyDictionary<string, decimal> TotalsByMethod,
    IReadOnlyList<CashMovementDto> Movements);

public sealed record CashSessionRow(Guid Id, string Number, string RegisterName, string OpenedByName, DateTime OpenedAt, DateTime? ClosedAt, decimal ExpectedAmount, decimal? Difference, CashSessionStatus Status);

public sealed record ListCashRegisters : IQuery<IReadOnlyList<CashRegisterDto>>;
public sealed record SaveCashRegister(CashRegisterDto Register) : ICommand<CashRegisterDto>;
public sealed record ListCashSessions(PageRequest Page) : IQuery<PagedResult<CashSessionRow>>;
public sealed record GetCashSession(Guid Id) : IQuery<CashSessionDto>;
public sealed record OpenCashSession(Guid CashRegisterId, decimal OpeningFloat) : ICommand<CashSessionDto>;
public sealed record AddCashMovement(Guid SessionId, CashMovementType Type, decimal Amount, string Reason) : ICommand<CashSessionDto>;
public sealed record CloseCashSession(Guid SessionId, decimal CountedAmount, string? Notes) : ICommand<CashSessionDto>;

public sealed record PosLine(Guid VariantId, decimal Quantity, decimal? UnitPriceHt, decimal DiscountPercent);
public sealed record PosPayment(PaymentMethod Method, decimal Amount, string? Reference);
public sealed record PosReceipt(Guid InvoiceId, string InvoiceNumber, Guid SalesOrderId, decimal TotalTtc, decimal Paid, decimal Change);

/// <summary>
/// Counter sale in one step: order (channel POS) → delivery with FEFO lots → invoice issued → payments.
/// Everything runs in one transaction: either the whole sale is recorded or nothing is.
/// </summary>
public sealed record PosSale(Guid SessionId, Guid? CustomerId, IReadOnlyList<PosLine> Lines, IReadOnlyList<PosPayment> Payments) : ICommand<PosReceipt>;

internal sealed class PosSaleValidator : AbstractValidator<PosSale>
{
    public PosSaleValidator()
    {
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(l => l.RuleFor(x => x.Quantity).GreaterThan(0));
        RuleForEach(x => x.Payments).ChildRules(p => p.RuleFor(x => x.Amount).GreaterThan(0));
    }
}

internal sealed class AddCashMovementValidator : AbstractValidator<AddCashMovement>
{
    public AddCashMovementValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty();
        RuleFor(x => x.Type).Must(t => t is CashMovementType.CashIn or CashMovementType.CashOut or CashMovementType.Expense).WithMessage("Only cash in, cash out or expense can be entered by hand.");
    }
}

internal sealed class CashHandlers(IAppDbContext db, INumberSequence numbers, IDispatcher dispatcher, IAuditTrail audit, ICurrentUser user)
    : IQueryHandler<ListCashRegisters, IReadOnlyList<CashRegisterDto>>, ICommandHandler<SaveCashRegister, CashRegisterDto>, IQueryHandler<ListCashSessions, PagedResult<CashSessionRow>>,
        IQueryHandler<GetCashSession, CashSessionDto>, ICommandHandler<OpenCashSession, CashSessionDto>, ICommandHandler<AddCashMovement, CashSessionDto>,
        ICommandHandler<CloseCashSession, CashSessionDto>, ICommandHandler<PosSale, PosReceipt>
{
    public async Task<IReadOnlyList<CashRegisterDto>> Handle(ListCashRegisters q, CancellationToken ct) =>
        await db.CashRegisters.AsNoTracking().OrderBy(r => r.Name)
            .Select(r => new CashRegisterDto(r.Id, r.Code, r.Name, r.WarehouseId, r.IsActive,
                db.CashSessions.Where(s => s.CashRegisterId == r.Id && s.Status == CashSessionStatus.Open).Select(s => (Guid?)s.Id).FirstOrDefault()))
            .ToListAsync(ct);

    public async Task<CashRegisterDto> Handle(SaveCashRegister c, CancellationToken ct)
    {
        var r = c.Register.Id is { } id ? await db.CashRegisters.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("CashRegister", id) : db.CashRegisters.Add(new CashRegister()).Entity;
        r.Code = c.Register.Code.Trim().ToUpperInvariant();
        r.Name = c.Register.Name.Trim();
        r.WarehouseId = c.Register.WarehouseId;
        r.IsActive = c.Register.IsActive;
        await db.SaveChangesAsync(ct);
        return (await Handle(new ListCashRegisters(), ct)).First(x => x.Id == r.Id);
    }

    public Task<PagedResult<CashSessionRow>> Handle(ListCashSessions q, CancellationToken ct) =>
        (from s in db.CashSessions.AsNoTracking()
         join u in db.Users on s.OpenedBy equals u.Id
         orderby s.OpenedAt descending
         select new CashSessionRow(s.Id, s.Number, s.CashRegister!.Name, u.FullName, s.OpenedAt, s.ClosedAt,
             s.OpeningFloat + s.Movements.Sum(m => m.Amount), s.Difference, s.Status)).ToPageAsync(q.Page, ct);

    public async Task<CashSessionDto> Handle(GetCashSession q, CancellationToken ct)
    {
        var s = await db.CashSessions.AsNoTracking().Include(x => x.CashRegister).Include(x => x.Movements).FirstOrDefaultAsync(x => x.Id == q.Id, ct) ?? throw new NotFoundException("CashSession", q.Id);
        var userIds = s.Movements.Select(m => m.UserId).Append(s.OpenedBy).Where(u => u != null).Select(u => u!.Value).Distinct().ToList();
        var users = await db.Users.Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName, ct);
        var totals = await db.Payments.AsNoTracking().Where(p => p.CashSessionId == s.Id && p.Status == PaymentStatus.Validated)
            .GroupBy(p => p.Method).Select(g => new { g.Key, Sum = g.Sum(p => p.Direction == PaymentDirection.In ? p.Amount : -p.Amount) }).ToListAsync(ct);
        return new CashSessionDto(s.Id, s.Number, s.CashRegisterId, s.CashRegister!.Name, s.CashRegister.WarehouseId, users.GetValueOrDefault(s.OpenedBy) ?? "", s.OpenedAt, s.OpeningFloat,
            s.ClosedAt, s.Status == CashSessionStatus.Open ? s.OpeningFloat + s.Movements.Sum(m => m.Amount) : s.ExpectedAmount, s.CountedAmount, s.Difference, s.Status,
            totals.ToDictionary(t => t.Key.ToString(), t => t.Sum),
            s.Movements.OrderByDescending(m => m.At).Select(m => new CashMovementDto(m.Id, m.Type, m.Amount, m.Reason, m.At, m.UserId is { } uid ? users.GetValueOrDefault(uid) : null)).ToList());
    }

    public async Task<CashSessionDto> Handle(OpenCashSession c, CancellationToken ct)
    {
        if (c.OpeningFloat < 0) throw new DomainException("NEGATIVE_AMOUNT", "The opening float cannot be negative.");
        if (await db.CashSessions.AnyAsync(s => s.CashRegisterId == c.CashRegisterId && s.Status == CashSessionStatus.Open, ct))
        {
            throw new ConflictException("CASH_SESSION_OPEN", "A session is already open on this register.");
        }

        var session = db.CashSessions.Add(new CashSession
        {
            Number = await numbers.NextAsync(DocumentType.CashSession, DateOnly.FromDateTime(DateTime.UtcNow), ct), CashRegisterId = c.CashRegisterId,
            OpenedBy = user.UserId ?? throw new ForbiddenException("Authenticated user required."), OpenedAt = DateTime.UtcNow, OpeningFloat = c.OpeningFloat,
        }).Entity;
        audit.Record("CashSessionOpened", nameof(CashSession), session.Id, new { session.Number, c.OpeningFloat });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetCashSession(session.Id), ct);
    }

    private async Task<CashSession> OpenSessionAsync(Guid id, CancellationToken ct)
    {
        var s = await db.CashSessions.Include(x => x.Movements).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("CashSession", id);
        if (s.Status != CashSessionStatus.Open) throw new DomainException("CASH_SESSION_CLOSED", "This cash session is closed.");
        return s;
    }

    public async Task<CashSessionDto> Handle(AddCashMovement c, CancellationToken ct)
    {
        var s = await OpenSessionAsync(c.SessionId, ct);
        var amount = c.Type == CashMovementType.CashIn ? c.Amount : -c.Amount;
        if (amount < 0 && s.OpeningFloat + s.Movements.Sum(m => m.Amount) + amount < 0) throw new DomainException("CASH_INSUFFICIENT", "Not enough cash in the drawer.");
        db.CashMovements.Add(new CashMovement { CashSessionId = s.Id, Type = c.Type, Amount = amount, Reason = c.Reason.Trim(), At = DateTime.UtcNow, UserId = user.UserId });
        audit.Record("CashMovement", nameof(CashSession), s.Id, new { c.Type, c.Amount, c.Reason });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetCashSession(s.Id), ct);
    }

    public async Task<CashSessionDto> Handle(CloseCashSession c, CancellationToken ct)
    {
        var s = await OpenSessionAsync(c.SessionId, ct);
        s.ExpectedAmount = s.OpeningFloat + s.Movements.Sum(m => m.Amount);
        s.CountedAmount = c.CountedAmount;
        s.Difference = c.CountedAmount - s.ExpectedAmount;
        s.ClosedAt = DateTime.UtcNow;
        s.ClosedBy = user.UserId;
        s.Notes = c.Notes;
        s.Status = CashSessionStatus.Closed;
        audit.Record("CashSessionClosed", nameof(CashSession), s.Id, new { s.Number, s.ExpectedAmount, s.CountedAmount, s.Difference });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetCashSession(s.Id), ct);
    }

    public async Task<PosReceipt> Handle(PosSale c, CancellationToken ct)
    {
        var session = await db.CashSessions.Include(s => s.CashRegister).FirstOrDefaultAsync(s => s.Id == c.SessionId, ct) ?? throw new NotFoundException("CashSession", c.SessionId);
        if (session.Status != CashSessionStatus.Open) throw new DomainException("CASH_SESSION_CLOSED", "Open the cash register first.");
        var customerId = c.CustomerId ?? await WalkInCustomerAsync(ct);
        var warehouseId = session.CashRegister!.WarehouseId;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var lines = new List<LineInput>();
        foreach (var l in c.Lines)
        {
            var price = l.UnitPriceHt ?? (await dispatcher.Query(new GetCustomerPrice(customerId, l.VariantId, l.Quantity), ct)).UnitPriceHt;
            lines.Add(new LineInput(null, l.VariantId, l.Quantity, price, l.DiscountPercent));
        }

        var order = await dispatcher.Send(new SaveSalesOrder(null, customerId, warehouseId, today, "Vente comptoir", lines), ct);
        var orderEntity = await db.SalesOrders.FirstAsync(o => o.Id == order.Id, ct);
        orderEntity.Channel = Domain.Sales.SalesChannel.Pos;
        await dispatcher.Send(new ConfirmSalesOrder(order.Id), ct);
        var delivery = await dispatcher.Send(new CreateDelivery(order.Id), ct);
        if (delivery.Lines.Sum(l => l.Quantity) < lines.Sum(l => l.Quantity)) throw new DomainException("INSUFFICIENT_STOCK", "Not enough sellable stock for this sale.");
        await dispatcher.Send(new ValidateDelivery(delivery.Id, MovementType.PosSale), ct);
        var invoice = await dispatcher.Send(new CreateInvoiceFromDeliveries([delivery.Id]), ct);
        invoice = await dispatcher.Send(new IssueInvoice(invoice.Id), ct);

        // Cash given above the total is change handed back: only the amount due is recorded.
        var due = invoice.TotalTtc;
        var paid = 0m;
        foreach (var p in c.Payments.OrderBy(p => p.Method == PaymentMethod.Cash))
        {
            var amount = Math.Min(p.Amount, due - paid);
            if (amount <= 0) break;
            await dispatcher.Send(new RecordPayment(PaymentDirection.In, customerId, null, p.Method, amount, today, p.Reference, null, null,
                [new AllocationInput(invoice.Id, null, amount)], session.Id), ct);
            paid += amount;
        }

        var given = c.Payments.Sum(p => p.Amount);
        audit.Record("PosSale", nameof(PosSale), invoice.Id, new { invoice.Number, invoice.TotalTtc, Session = session.Number });
        return new PosReceipt(invoice.Id, invoice.Number, order.Id, invoice.TotalTtc, paid, Math.Max(0, given - due));
    }

    /// <summary>Anonymous counter customer, created once per tenant.</summary>
    private async Task<Guid> WalkInCustomerAsync(CancellationToken ct)
    {
        const string code = "COMPTOIR";
        var id = await db.Customers.Where(x => x.Code == code).Select(x => (Guid?)x.Id).FirstOrDefaultAsync(ct);
        if (id is not null) return id.Value;
        var customer = db.Customers.Add(new Customer { Code = code, Name = "Client comptoir", Type = CustomerType.Individual }).Entity;
        await db.SaveChangesAsync(ct);
        return customer.Id;
    }
}
