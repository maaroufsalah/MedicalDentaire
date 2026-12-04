using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Accounting;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Catalog;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Partners;
using MedicalDentaire.Application.Purchasing;
using MedicalDentaire.Application.Sales;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Accounting;
using MedicalDentaire.Domain.Partners;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Sales;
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

/// <summary>A counter line; serial-tracked products carry one scanned serial per unit.</summary>
public sealed record PosLine(Guid VariantId, decimal Quantity, decimal? UnitPriceHt, decimal DiscountPercent, IReadOnlyList<string>? Serials = null);
public sealed record PosPayment(PaymentMethod Method, decimal Amount, string? Reference);
/// <summary><paramref name="InvoiceId"/> and <paramref name="InvoiceNumber"/> name the sales document issued: a ticket or an invoice (<paramref name="Kind"/>).</summary>
public sealed record PosReceipt(Guid InvoiceId, string InvoiceNumber, Guid SalesOrderId, decimal TotalTtc, decimal Paid, decimal Change, decimal StampDuty = 0,
    InvoiceKind Kind = InvoiceKind.Ticket);

/// <summary>
/// Counter sale in one step: order (channel POS) → delivery with FEFO lots → ticket or invoice issued → payments.
/// Everything runs in one transaction: either the whole sale is recorded or nothing is. A ticket (the default) has its
/// own number sequence; an invoice needs a customer with an ICE and takes the legal invoice number.
/// </summary>
public sealed record PosSale(Guid SessionId, Guid? CustomerId, IReadOnlyList<PosLine> Lines, IReadOnlyList<PosPayment> Payments, InvoiceKind Document = InvoiceKind.Ticket)
    : ICommand<PosReceipt>;

internal sealed class PosSaleValidator : AbstractValidator<PosSale>
{
    public PosSaleValidator()
    {
        // The sale runs the order and payment steps directly (not through the dispatcher), so their input rules live here.
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(l =>
        {
            l.RuleFor(x => x.Quantity).GreaterThan(0);
            l.RuleFor(x => x.UnitPriceHt).GreaterThanOrEqualTo(0).When(x => x.UnitPriceHt is not null);
            l.RuleFor(x => x.DiscountPercent).InclusiveBetween(0, 100);
        });
        RuleForEach(x => x.Payments).ChildRules(p =>
        {
            p.RuleFor(x => x.Amount).GreaterThan(0);
            p.RuleFor(x => x.Method).IsInEnum();
            p.RuleFor(x => x.Reference).MaximumLength(100);
            p.RuleFor(x => x.Reference).NotEmpty().When(x => x.Method is PaymentMethod.Cheque or PaymentMethod.Transfer)
                .WithErrorCode(ValidationCodes.PaymentReferenceRequired).WithMessage("Cheque or transfer number is required.");
        });
    }
}

internal sealed class SaveCashRegisterValidator : AbstractValidator<SaveCashRegister>
{
    public SaveCashRegisterValidator()
    {
        RuleFor(x => x.Register.Code).NotEmpty().MaximumLength(20);
        RuleFor(x => x.Register.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Register.WarehouseId).NotEmpty();
    }
}

internal sealed class OpenCashSessionValidator : AbstractValidator<OpenCashSession>
{
    public OpenCashSessionValidator()
    {
        RuleFor(x => x.CashRegisterId).NotEmpty();
        RuleFor(x => x.OpeningFloat).GreaterThanOrEqualTo(0);
    }
}

internal sealed class CloseCashSessionValidator : AbstractValidator<CloseCashSession>
{
    public CloseCashSessionValidator()
    {
        RuleFor(x => x.CountedAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Notes).MaximumLength(ValidationRules.Text);
    }
}

internal sealed class AddCashMovementValidator : AbstractValidator<AddCashMovement>
{
    public AddCashMovementValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(ValidationRules.Text);
        RuleFor(x => x.Type).Must(t => t is CashMovementType.CashIn or CashMovementType.CashOut or CashMovementType.Expense).WithErrorCode(ValidationCodes.CashMovementTypeManual).WithMessage("Only cash in, cash out or expense can be entered by hand.");
    }
}

internal sealed class CashHandlers(IAppDbContext db, INumberSequence numbers, IAuditTrail audit, ICurrentUser user, ICustomerPricing pricing, IPriceResolver prices,
        QuoteAndOrderHandlers orders, DeliveryHandlers deliveries, InvoicingHandlers invoicing, PaymentHandlers payments)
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

    /// <summary>
    /// A counter sale is the back-office chain (order, delivery, invoice, payment) run in one unit of work. It calls
    /// the steps of those handlers on the tracked documents instead of dispatching each command: no document is
    /// reloaded, no screen DTO is built in between, and the whole sale is saved in a few round-trips.
    /// </summary>
    public async Task<PosReceipt> Handle(PosSale c, CancellationToken ct)
    {
        var session = await db.CashSessions.Include(s => s.CashRegister).FirstOrDefaultAsync(s => s.Id == c.SessionId, ct) ?? throw new NotFoundException("CashSession", c.SessionId);
        if (session.Status != CashSessionStatus.Open) throw new DomainException("CASH_SESSION_CLOSED", "Open the cash register first.");
        var posSettings = await PosSettingsLoader.LoadAsync(db, ct);
        var disabled = c.Payments.FirstOrDefault(p => !posSettings.PaymentMethods.Contains(p.Method.ToString()));
        if (disabled is not null)
        {
            throw new DomainException("PAYMENT_METHOD_DISABLED", $"{disabled.Method} is not accepted at this POS.", new Dictionary<string, object?> { ["method"] = disabled.Method.ToString() });
        }

        if (c.Document == InvoiceKind.Invoice) await PosRules.EnsureInvoiceableAsync(db, c.CustomerId, ct);
        var (customerId, customerName) = c.CustomerId is { } id
            ? (id, await db.Customers.Where(x => x.Id == id).Select(x => x.Name).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Customer", id))
            : await WalkInCustomerAsync(ct);
        var warehouseId = session.CashRegister!.WarehouseId;
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var serials = await CheckSerialsAsync(warehouseId, c.Lines, ct);

        // Lines without a typed price take the customer's price, resolved for the whole cart at once.
        var unpriced = c.Lines.Where(l => l.UnitPriceHt is null).Select(l => (l.VariantId, l.Quantity)).ToList();
        var catalog = unpriced.Count == 0 ? new Dictionary<(Guid, decimal), decimal>()
            : await prices.ResolveManyAsync(unpriced, await pricing.PriceListForAsync(customerId, ct), ct);
        var lines = c.Lines.Select(l => new LineInput(null, l.VariantId, l.Quantity, l.UnitPriceHt ?? catalog[(l.VariantId, l.Quantity)], l.DiscountPercent)).ToList();

        var order = await orders.SaveOrderAsync(new SaveSalesOrder(null, customerId, warehouseId, today, "Vente comptoir", lines), ct);
        order.Channel = Domain.Sales.SalesChannel.Pos;
        order.AmountReceived = c.Payments.Sum(p => p.Amount);
        await orders.ConfirmAsync(order, reserve: false, ct);
        var delivery = await deliveries.DraftForOrderAsync(order, ct);
        if (delivery.Lines.Sum(l => l.Quantity) < lines.Sum(l => l.Quantity)) throw new DomainException("INSUFFICIENT_STOCK", "Not enough sellable stock for this sale.");
        AssignSerials(delivery, serials);
        await deliveries.ValidateAsync(delivery, order, customerName, MovementType.PosSale, consumeReservations: false, ct);
        var invoice = await invoicing.DraftFromDeliveriesAsync([delivery], order.Lines.ToDictionary(l => l.Id), ct);
        invoice.Kind = c.Document;
        await invoicing.IssueAsync(invoice, delivery.Lines, [order], ct);

        // Cash given above the total is change handed back: only the amount due is recorded. When the stamp duty is
        // added on top (D71), the cash handed over must also cover it: the allocated part is the largest amount whose
        // amount + duty fits in the cash given.
        var due = invoice.TotalTtc;
        var paid = 0m;
        var dutyOnTop = 0m;
        var settings = await AccountingSettingsLoader.LoadAsync(db, ct);
        foreach (var p in c.Payments.OrderBy(p => p.Method == PaymentMethod.Cash))
        {
            var amount = Math.Min(p.Amount, due - paid);
            if (p.Method == PaymentMethod.Cash && settings is { StampDutyEnabled: true, StampDutyChargedToCustomer: true } && amount + settings.StampDuty(amount) > p.Amount)
            {
                amount = Math.Min(amount, StampDutyRule.CoverableAmount(p.Amount, settings.StampDuty));
            }

            if (amount <= 0) break;
            var payment = await payments.RecordAsync(new RecordPayment(PaymentDirection.In, customerId, null, p.Method, amount, today, p.Reference, null, null,
                [new AllocationInput(invoice.Id, null, amount)], session.Id), ct);
            paid += amount;
            if (payment.StampDutyChargedToCustomer) dutyOnTop += payment.StampDuty;
        }

        var given = c.Payments.Sum(p => p.Amount);
        audit.Record("PosSale", nameof(PosSale), invoice.Id, new
        {
            invoice.Number, Kind = invoice.Kind.ToString(), invoice.TotalTtc, Session = session.Number, StampDuty = dutyOnTop,
            Payments = c.Payments.Select(p => new { Method = p.Method.ToString(), p.Amount }).ToList(),
        });
        await db.SaveChangesAsync(ct);
        return new PosReceipt(invoice.Id, invoice.Number, order.Id, invoice.TotalTtc, paid, Math.Max(0, given - paid - dutyOnTop), dutyOnTop, invoice.Kind);
    }

    private sealed record CheckedSerial(string Serial, Guid LocationId, Guid? LotId);

    /// <summary>
    /// Checks the scanned serials before anything is written, so the cashier gets a precise error:
    /// one serial per unit for serial-tracked products, none elsewhere, no serial twice, each serial known,
    /// of the line's product, in stock in the register's warehouse and not already on another open delivery.
    /// </summary>
    private async Task<Dictionary<Guid, List<CheckedSerial>>> CheckSerialsAsync(Guid warehouseId, IReadOnlyList<PosLine> posLines, CancellationToken ct)
    {
        static List<string> Clean(PosLine l) => (l.Serials ?? []).Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
        var variantIds = posLines.Select(l => l.VariantId).Distinct().ToList();
        var tracked = await db.Variants.Where(v => variantIds.Contains(v.Id) && v.Product!.TrackSerials).ToDictionaryAsync(v => v.Id, v => v.Sku, ct);
        var all = posLines.SelectMany(Clean).ToList();
        var twice = all.GroupBy(s => s, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (twice is not null) throw new DomainException("SERIAL_SCANNED_TWICE", $"Serial {twice.Key} is scanned twice.", new Dictionary<string, object?> { ["serial"] = twice.Key });
        foreach (var line in posLines)
        {
            var count = Clean(line).Count;
            if (!tracked.TryGetValue(line.VariantId, out var sku))
            {
                if (count > 0) throw new DomainException("SERIALS_NOT_TRACKED", "This product is not tracked by serial number.");
                continue;
            }

            if (line.Quantity != Math.Floor(line.Quantity) || count != (int)line.Quantity)
            {
                throw new DomainException("SERIALS_REQUIRED", $"{sku}: {line.Quantity:0} serial number(s) expected, {count} given.",
                new Dictionary<string, object?> { ["sku"] = sku, ["expected"] = line.Quantity, ["given"] = count });
            }
        }

        var result = new Dictionary<Guid, List<CheckedSerial>>();
        if (all.Count == 0) return result;
        var rows = await db.SerialNumbers.Where(s => all.Contains(s.Serial)).Select(s => new { s.Serial, s.VariantId, s.Status, s.LocationId, s.LotId }).ToListAsync(ct);
        var locationIds = rows.Where(r => r.LocationId != null).Select(r => r.LocationId!.Value).Distinct().ToList();
        var warehouseOf = await db.Locations.Where(l => locationIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, l => l.WarehouseId, ct);
        // A serial already put on a draft delivery note is promised to another customer.
        var onDrafts = (await (from l in db.DeliveryNoteLines
                               join d in db.DeliveryNotes on l.DeliveryNoteId equals d.Id
                               where d.Status == DeliveryStatus.Draft && l.Serials.Count > 0 && variantIds.Contains(l.VariantId)
                               select new { l.VariantId, l.Serials }).ToListAsync(ct))
            .SelectMany(l => l.Serials.Select(s => (l.VariantId, s))).ToHashSet();

        foreach (var line in posLines.Where(l => tracked.ContainsKey(l.VariantId)))
        {
            var list = result.TryGetValue(line.VariantId, out var existing) ? existing : result[line.VariantId] = [];
            foreach (var serial in Clean(line))
            {
                var row = rows.FirstOrDefault(r => r.VariantId == line.VariantId && r.Serial == serial);
                if (row is null)
                {
                    throw rows.Any(r => r.Serial == serial)
                        ? new DomainException("SERIAL_OTHER_PRODUCT", $"Serial {serial} belongs to another product.", new Dictionary<string, object?> { ["serial"] = serial })
                        : new DomainException("SERIAL_UNKNOWN", $"Serial {serial} is unknown.", new Dictionary<string, object?> { ["serial"] = serial });
                }

                if (row.Status != SerialStatus.InStock || row.LocationId is not { } locationId || warehouseOf.GetValueOrDefault(locationId) != warehouseId
                    || onDrafts.Contains((line.VariantId, serial)))
                {
                    throw new DomainException("SERIAL_NOT_AVAILABLE", $"Serial {serial} is not available in this warehouse (sold, reserved or elsewhere).", new Dictionary<string, object?> { ["serial"] = serial });
                }

                list.Add(new CheckedSerial(serial, locationId, row.LotId));
            }
        }

        return result;
    }

    /// <summary>
    /// The delivery proposal picks locations FEFO, but a serial-tracked item must leave from where that
    /// exact serial sits: its lines are rebuilt as one line per scanned serial (location and lot of the serial),
    /// spread over the order lines of that product in their order.
    /// </summary>
    private static void AssignSerials(DeliveryNote delivery, Dictionary<Guid, List<CheckedSerial>> serials)
    {
        foreach (var (variantId, scanned) in serials)
        {
            var perOrderLine = delivery.Lines.Where(l => l.VariantId == variantId).GroupBy(l => l.SalesOrderLineId)
                .Select(g => (OrderLineId: g.Key, Quantity: (int)g.Sum(l => l.Quantity))).ToList();
            if (perOrderLine.Sum(x => x.Quantity) != scanned.Count) throw new DomainException("SERIALS_REQUIRED", "One serial number per unit is required.");
            delivery.Lines.RemoveAll(l => l.VariantId == variantId);
            var next = 0;
            foreach (var (orderLineId, quantity) in perOrderLine)
            {
                foreach (var s in scanned.Skip(next).Take(quantity))
                {
                    delivery.Lines.Add(new DeliveryNoteLine
                    {
                        SalesOrderLineId = orderLineId, VariantId = variantId, Quantity = 1, PickedQuantity = 1, LocationId = s.LocationId, LotId = s.LotId, Serials = [s.Serial],
                    });
                }

                next += quantity;
            }
        }
    }

    /// <summary>Anonymous counter customer, created once per tenant.</summary>
    private async Task<(Guid Id, string Name)> WalkInCustomerAsync(CancellationToken ct)
    {
        const string code = "COMPTOIR";
        var known = await db.Customers.Where(x => x.Code == code).Select(x => new { x.Id, x.Name }).FirstOrDefaultAsync(ct);
        if (known is not null) return (known.Id, known.Name);
        var customer = db.Customers.Add(new Customer { Code = code, Name = "Client comptoir", Type = CustomerType.Individual }).Entity;
        await db.SaveChangesAsync(ct);
        return (customer.Id, customer.Name);
    }
}
