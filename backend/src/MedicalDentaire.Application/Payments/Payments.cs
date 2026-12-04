using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Accounting;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Payments;

public sealed record AllocationInput(Guid? InvoiceId, Guid? SupplierInvoiceId, decimal Amount, Guid? CreditNoteId = null);

public sealed record AllocationDto(Guid Id, Guid? InvoiceId, Guid? SupplierInvoiceId, string DocumentNumber, decimal Amount, Guid? CreditNoteId = null);

public sealed record PaymentDto(Guid Id, string Number, PaymentDirection Direction, Guid? CustomerId, Guid? SupplierId, string PartnerName, PaymentMethod Method, decimal Amount,
    DateOnly PaymentDate, string? Reference, DateOnly? ChequeDueDate, Guid? CashSessionId, PaymentStatus Status, string? Notes, decimal Unallocated, IReadOnlyList<AllocationDto> Allocations,
    decimal StampDuty = 0, bool StampDutyChargedToCustomer = false);

public sealed record PaymentRow(Guid Id, string Number, DateOnly PaymentDate, PaymentDirection Direction, string PartnerName, PaymentMethod Method, decimal Amount, decimal Unallocated, PaymentStatus Status, string? Reference);

public sealed record OpenDocument(Guid Id, string Number, DateOnly Date, DateOnly? DueDate, decimal TotalTtc, decimal Balance);

/// <summary>The partner is named here so the payment screen never needs Partners.View (a cashier collecting on an invoice).</summary>
public sealed record OpenDocuments(Guid PartnerId, string PartnerCode, string PartnerName, IReadOnlyList<OpenDocument> Documents);

public sealed record ListPayments(PageRequest Page, PaymentDirection? Direction, PaymentMethod? Method, DateOnly? From, DateOnly? To) : IQuery<PagedResult<PaymentRow>>;

public sealed record GetPayment(Guid Id) : IQuery<PaymentDto>;

/// <summary>Open invoices of a customer (or supplier invoices of a supplier), oldest first, to allocate a payment.</summary>
public sealed record ListOpenDocuments(Guid? CustomerId, Guid? SupplierId) : IQuery<OpenDocuments>;

/// <summary>
/// Records a payment and allocates it. Without explicit allocations the amount goes to the oldest
/// open invoices first. Cash payments are linked to the open cash session when there is one.
/// </summary>
public sealed record RecordPayment(PaymentDirection Direction, Guid? CustomerId, Guid? SupplierId, PaymentMethod Method, decimal Amount, DateOnly PaymentDate,
    string? Reference, DateOnly? ChequeDueDate, string? Notes, IReadOnlyList<AllocationInput>? Allocations, Guid? CashSessionId = null, bool AutoAllocate = true,
    bool WithoutStampDuty = false) : ICommand<PaymentDto>;

public sealed record CancelPayment(Guid Id, string Reason) : ICommand<PaymentDto>;

/// <summary>
/// Q4: pays customer credit back (outgoing customer payment) from one credit note, or from the customer's available credit notes
/// oldest first. Cash needs an open cash session (cash out of the drawer).
/// </summary>
public sealed record RefundCustomer(Guid CustomerId, Guid? CreditNoteId, decimal Amount, PaymentMethod Method, DateOnly PaymentDate, string? Reference, string? Notes) : ICommand<PaymentDto>;

internal sealed class RefundCustomerValidator : AbstractValidator<RefundCustomer>
{
    public RefundCustomerValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Method).Must(m => m is PaymentMethod.Cash or PaymentMethod.Cheque or PaymentMethod.Transfer)
            .WithErrorCode(ValidationCodes.RefundMethod).WithMessage("A refund is paid in cash, by cheque or by transfer.");
        RuleFor(x => x.Reference).MaximumLength(100);
        RuleFor(x => x.Reference).NotEmpty().When(x => x.Method is PaymentMethod.Cheque or PaymentMethod.Transfer)
            .WithErrorCode(ValidationCodes.PaymentReferenceRequired).WithMessage("Cheque or transfer number is required.");
        RuleFor(x => x.Notes).MaximumLength(300);
    }
}

/// <summary>Applies the unallocated rest of a payment (an advance) to open invoices of the same partner.</summary>
public sealed record AllocatePayment(Guid Id, IReadOnlyList<AllocationInput> Allocations) : ICommand<PaymentDto>;

internal sealed class AllocatePaymentValidator : AbstractValidator<AllocatePayment>
{
    public AllocatePaymentValidator()
    {
        RuleFor(x => x.Allocations).NotEmpty();
        RuleForEach(x => x.Allocations).ChildRules(a => a.RuleFor(x => x.Amount).GreaterThan(0));
    }
}

internal sealed class CancelPaymentValidator : AbstractValidator<CancelPayment>
{
    // Payment notes hold 500 characters and the reason is appended to them.
    public CancelPaymentValidator() => RuleFor(x => x.Reason).NotEmpty().MaximumLength(150);
}

internal sealed class RecordPaymentValidator : AbstractValidator<RecordPayment>
{
    public RecordPaymentValidator()
    {
        RuleFor(x => x.Amount).GreaterThan(0);
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.Method).IsInEnum();
        RuleFor(x => x).Must(x => (x.CustomerId is null) != (x.SupplierId is null))
            .WithErrorCode(ValidationCodes.PaymentPartnerExclusive).WithMessage("A payment belongs to exactly one customer or supplier.");
        RuleFor(x => x.Reference).MaximumLength(100);
        RuleFor(x => x.Reference).NotEmpty().When(x => x.Method is PaymentMethod.Cheque or PaymentMethod.Transfer)
            .WithErrorCode(ValidationCodes.PaymentReferenceRequired).WithMessage("Cheque or transfer number is required.");
        RuleFor(x => x.Notes).MaximumLength(300);
        RuleFor(x => x.ChequeDueDate).NotBefore(x => x.PaymentDate, ValidationCodes.DueBeforeDocumentDate, "The cheque due date cannot precede the payment date.")
            .When(x => x.Method == PaymentMethod.Cheque);
        RuleForEach(x => x.Allocations).ChildRules(a => a.RuleFor(x => x.Amount).GreaterThan(0));
        RuleFor(x => x.Allocations).Must((x, a) => a == null || a.Sum(i => i.Amount) <= x.Amount)
            .WithErrorCode(ValidationCodes.AllocationsExceedAmount).WithMessage("Allocations exceed the payment amount.");
    }
}

internal sealed class PaymentHandlers(IAppDbContext db, INumberSequence numbers, IAuditTrail audit, ICurrentUser user)
    : IQueryHandler<ListPayments, PagedResult<PaymentRow>>, IQueryHandler<GetPayment, PaymentDto>, IQueryHandler<ListOpenDocuments, OpenDocuments>,
        ICommandHandler<RecordPayment, PaymentDto>, ICommandHandler<CancelPayment, PaymentDto>, ICommandHandler<AllocatePayment, PaymentDto>, ICommandHandler<RefundCustomer, PaymentDto>
{
    public Task<PagedResult<PaymentRow>> Handle(ListPayments q, CancellationToken ct)
    {
        var src = db.Payments.AsNoTracking();
        if (q.Direction is { } d) src = src.Where(p => p.Direction == d);
        if (q.Method is { } m) src = src.Where(p => p.Method == m);
        if (q.From is { } from) src = src.Where(p => p.PaymentDate >= from);
        if (q.To is { } to) src = src.Where(p => p.PaymentDate <= to);
        var rows = from p in src
                   join c in db.Customers on p.CustomerId equals c.Id into cs
                   from c in cs.DefaultIfEmpty()
                   join s in db.Suppliers on p.SupplierId equals s.Id into ss
                   from s in ss.DefaultIfEmpty()
                   select new { p, Partner = c != null ? c.Name : s != null ? s.Name : "" };
        if (q.Page.Like is { } like) rows = rows.Where(r => EF.Functions.ILike(r.p.Number, like) || EF.Functions.ILike(r.Partner, like) || (r.p.Reference != null && EF.Functions.ILike(r.p.Reference, like)));
        return rows.OrderByDescending(r => r.p.PaymentDate).ThenByDescending(r => r.p.Number)
            .Select(r => new PaymentRow(r.p.Id, r.p.Number, r.p.PaymentDate, r.p.Direction, r.Partner, r.p.Method, r.p.Amount,
                r.p.Amount - r.p.Allocations.Sum(a => a.Amount), r.p.Status, r.p.Reference)).ToPageAsync(q.Page, ct);
    }

    public async Task<PaymentDto> Handle(GetPayment q, CancellationToken ct)
    {
        var p = await db.Payments.AsNoTracking().Include(x => x.Allocations).FirstOrDefaultAsync(x => x.Id == q.Id, ct) ?? throw new NotFoundException("Payment", q.Id);
        var partner = p.CustomerId is { } cid ? await db.Customers.Where(c => c.Id == cid).Select(c => c.Name).FirstAsync(ct)
            : await db.Suppliers.Where(s => s.Id == p.SupplierId).Select(s => s.Name).FirstAsync(ct);
        var invoiceIds = p.Allocations.Where(a => a.InvoiceId != null).Select(a => a.InvoiceId!.Value).ToList();
        var supplierInvoiceIds = p.Allocations.Where(a => a.SupplierInvoiceId != null).Select(a => a.SupplierInvoiceId!.Value).ToList();
        var creditNoteIds = p.Allocations.Where(a => a.CreditNoteId != null).Select(a => a.CreditNoteId!.Value).ToList();
        var numbersById = await db.Invoices.Where(i => invoiceIds.Contains(i.Id)).Select(i => new { i.Id, i.Number })
            .Concat(db.SupplierInvoices.Where(i => supplierInvoiceIds.Contains(i.Id)).Select(i => new { i.Id, i.Number }))
            .Concat(db.CreditNotes.Where(i => creditNoteIds.Contains(i.Id)).Select(i => new { i.Id, i.Number })).ToDictionaryAsync(x => x.Id, x => x.Number, ct);
        return new PaymentDto(p.Id, p.Number, p.Direction, p.CustomerId, p.SupplierId, partner, p.Method, p.Amount, p.PaymentDate, p.Reference, p.ChequeDueDate, p.CashSessionId,
            p.Status, p.Notes, p.Unallocated,
            p.Allocations.Select(a => new AllocationDto(a.Id, a.InvoiceId, a.SupplierInvoiceId, numbersById.GetValueOrDefault((a.InvoiceId ?? a.SupplierInvoiceId ?? a.CreditNoteId)!.Value) ?? "", a.Amount, a.CreditNoteId)).ToList(),
            p.StampDuty, p.StampDutyChargedToCustomer);
    }

    public async Task<OpenDocuments> Handle(ListOpenDocuments q, CancellationToken ct)
    {
        var partner = q.CustomerId is { } customerId
            ? await db.Customers.AsNoTracking().Where(c => c.Id == customerId).Select(c => new { c.Id, c.Code, c.Name }).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Customer", customerId)
            : q.SupplierId is { } supplierId
                ? await db.Suppliers.AsNoTracking().Where(s => s.Id == supplierId).Select(s => new { s.Id, s.Code, s.Name }).FirstOrDefaultAsync(ct) ?? throw new NotFoundException("Supplier", supplierId)
                : throw new DomainException("PARTNER_REQUIRED", "A customer or a supplier is required.");
        return new OpenDocuments(partner.Id, partner.Code, partner.Name, await OpenDocumentsAsync(q.CustomerId, q.SupplierId, ct));
    }

    private async Task<List<OpenDocument>> OpenDocumentsAsync(Guid? customerId, Guid? supplierId, CancellationToken ct)
    {
        if (customerId is { } cid)
        {
            return await db.Invoices.AsNoTracking()
                .Where(i => i.CustomerId == cid && (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid) && i.TotalTtc - i.PaidAmount - i.CreditedAmount > 0)
                .OrderBy(i => i.DueDate ?? i.DocumentDate).ThenBy(i => i.Number)
                .Select(i => new OpenDocument(i.Id, i.Number, i.DocumentDate, i.DueDate, i.TotalTtc, i.TotalTtc - i.PaidAmount - i.CreditedAmount)).ToListAsync(ct);
        }

        return await db.SupplierInvoices.AsNoTracking()
            .Where(i => i.SupplierId == supplierId && (i.Status == SupplierInvoiceStatus.Validated || i.Status == SupplierInvoiceStatus.PartiallyPaid) && i.TotalTtc - i.PaidAmount - i.CreditedAmount > 0)
            .OrderBy(i => i.DueDate ?? i.DocumentDate).ThenBy(i => i.Number)
            .Select(i => new OpenDocument(i.Id, i.Number, i.DocumentDate, i.DueDate, i.TotalTtc, i.TotalTtc - i.PaidAmount - i.CreditedAmount)).ToListAsync(ct);
    }

    public async Task<PaymentDto> Handle(RecordPayment c, CancellationToken ct)
    {
        var payment = await RecordAsync(c, ct);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetPayment(payment.Id), ct);
    }

    /// <summary>Records and allocates the payment in the change tracker; the caller validates the command and saves.</summary>
    /// <param name="stampDuty">
    /// Duty already worked out by the caller from the cash received (courier remittances, D71): applied as is instead of
    /// the rule on <see cref="RecordPayment.Amount"/>. Kept off the command so an API client can never set a duty.
    /// </param>
    internal async Task<Payment> RecordAsync(RecordPayment c, CancellationToken ct, (decimal Duty, bool ChargedToCustomer)? stampDuty = null)
    {
        var payment = new Payment
        {
            Number = await numbers.NextAsync(c.Direction == PaymentDirection.In ? DocumentType.PaymentIn : DocumentType.PaymentOut, c.PaymentDate, ct),
            Direction = c.Direction, CustomerId = c.CustomerId, SupplierId = c.SupplierId, Method = c.Method, Amount = c.Amount, PaymentDate = c.PaymentDate,
            Reference = c.Reference, ChequeDueDate = c.ChequeDueDate, Notes = c.Notes,
        };

        var allocations = c.Allocations is { Count: > 0 } ? c.Allocations.ToList()
            : c.AutoAllocate && (c.CustomerId != null) == (c.Direction == PaymentDirection.In)
                ? Allocation.Distribute(c.Amount, await OpenDocumentsAsync(c.CustomerId, c.SupplierId, ct), d => d.Balance)
                    .Select(x => c.CustomerId != null ? new AllocationInput(x.Document.Id, null, x.Amount) : new AllocationInput(null, x.Document.Id, x.Amount)).ToList()
                : [];

        await ApplyAsync(payment, allocations, ct);

        // Droit de timbre (D71): customer cash collections only, kept apart from the allocated amount.
        if (stampDuty is { Duty: > 0 } given)
        {
            payment.StampDuty = given.Duty;
            payment.StampDutyChargedToCustomer = given.ChargedToCustomer;
        }
        else if (c is { Direction: PaymentDirection.In, Method: PaymentMethod.Cash, CustomerId: not null, WithoutStampDuty: false })
        {
            var settings = await AccountingSettingsLoader.LoadAsync(db, ct);
            if (settings.StampDutyEnabled)
            {
                payment.StampDuty = settings.StampDuty(c.Amount);
                payment.StampDutyChargedToCustomer = settings.StampDutyChargedToCustomer;
            }
        }

        // A counter sale attaches every payment (card, cheque, transfer too) to its session, so the session shows
        // all its takings by method; only cash goes through the drawer. A cash payment made elsewhere goes to the
        // open session of the user's register when there is one.
        var session = c.CashSessionId is { } sid
            ? db.CashSessions.Local.FirstOrDefault(s => s.Id == sid && s.Status == CashSessionStatus.Open)
              ?? await db.CashSessions.FirstOrDefaultAsync(s => s.Id == sid && s.Status == CashSessionStatus.Open, ct) ?? throw new DomainException("CASH_SESSION_CLOSED", "This cash session is closed.")
            : c.Method == PaymentMethod.Cash
                ? await db.CashSessions.Where(s => s.Status == CashSessionStatus.Open && s.OpenedBy == user.UserId).OrderByDescending(s => s.OpenedAt).FirstOrDefaultAsync(ct)
                : null;
        if (session is not null)
        {
            payment.CashSessionId = session.Id;
            if (c.Method == PaymentMethod.Cash)
            {
                if (c.Direction == PaymentDirection.Out)
                {
                    // Cash only leaves the drawer if it is there (CORE-01): load the session's movements, saved or not.
                    await db.CashMovements.Where(m => m.CashSessionId == session.Id).LoadAsync(ct);
                    if (!CashBalance.CanPayOut(session, c.Amount)) throw new DomainException("CASH_INSUFFICIENT", "Not enough cash in the drawer.");
                }

                db.CashMovements.Add(new CashMovement
                {
                    CashSessionId = session.Id, PaymentId = payment.Id, At = DateTime.UtcNow, UserId = user.UserId,
                    Type = c.Direction == PaymentDirection.In ? (c.CashSessionId is null ? CashMovementType.Collection : CashMovementType.Sale)
                        : c.CustomerId != null ? CashMovementType.Refund : CashMovementType.Expense,
                    Amount = c.Direction == PaymentDirection.In ? payment.CashTotal : -c.Amount, Reason = payment.Number,
                });
            }
        }

        db.Payments.Add(payment);
        audit.Record(c.Direction == PaymentDirection.In ? "PaymentReceived" : "PaymentMade", nameof(Payment), payment.Id, new { payment.Number, payment.Amount, payment.Method, payment.StampDuty });
        return payment;
    }

    /// <summary>Collecting and paying are separate rights: acting on a payment needs the one of its direction.</summary>
    private void EnsureCanHandle(Payment p)
    {
        var permission = p.Direction == PaymentDirection.In ? Security.Permissions.Payments.Collect : Security.Permissions.Payments.Disburse;
        if (!user.Can(permission)) throw new ForbiddenException($"This action requires the {permission} permission.");
    }

    private async Task ApplyAsync(Payment payment, IEnumerable<AllocationInput> allocations, CancellationToken ct)
    {
        foreach (var a in allocations)
        {
            // Money in pays customer invoices; money out pays supplier invoices or refunds a customer credit note.
            var expected = a.CreditNoteId is not null ? payment.CustomerId != null && payment.Direction == PaymentDirection.Out
                : a.InvoiceId is not null ? payment.Direction == PaymentDirection.In
                : payment.Direction == PaymentDirection.Out;
            if (!expected) throw new DomainException("ALLOCATION_DIRECTION", "This document cannot be settled by a payment in this direction.");
            if (a.CreditNoteId is { } creditNoteId)
            {
                var credit = await db.CreditNotes.FirstOrDefaultAsync(x => x.Id == creditNoteId && x.CustomerId == payment.CustomerId, ct) ?? throw new NotFoundException("CreditNote", creditNoteId);
                if (credit.Status != CreditNoteStatus.Issued) throw new DomainException("CREDIT_NOTE_NOT_ISSUED", "Only an issued credit note can be refunded.");
                if (Allocation.Exceeds(a.Amount, credit.Available))
                {
                    throw new DomainException("REFUND_EXCEEDS_CREDIT", $"{credit.Number}: amount exceeds the available credit.", new Dictionary<string, object?> { ["number"] = credit.Number, ["available"] = credit.Available });
                }

                credit.RefundedAmount += a.Amount;
            }
            else if (a.InvoiceId is { } invoiceId)
            {
                // A counter sale pays the invoice it has just issued, still unsaved in the change tracker.
                var invoice = db.Invoices.Local.FirstOrDefault(i => i.Id == invoiceId && i.CustomerId == payment.CustomerId)
                    ?? await db.Invoices.FirstOrDefaultAsync(i => i.Id == invoiceId && i.CustomerId == payment.CustomerId, ct) ?? throw new NotFoundException("Invoice", invoiceId);
                if (invoice.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled) throw new DomainException("INVOICE_NOT_ISSUED", "Only issued invoices can be paid.");
                if (Allocation.Exceeds(a.Amount, invoice.Balance)) throw new DomainException("ALLOCATION_TOO_LARGE", $"{invoice.Number}: amount exceeds the balance.", new Dictionary<string, object?> { ["number"] = invoice.Number, ["balance"] = invoice.Balance });
                invoice.PaidAmount += a.Amount;
                invoice.RefreshPaymentStatus();
            }
            else if (a.SupplierInvoiceId is { } supplierInvoiceId)
            {
                var invoice = await db.SupplierInvoices.FirstOrDefaultAsync(i => i.Id == supplierInvoiceId && i.SupplierId == payment.SupplierId, ct) ?? throw new NotFoundException("SupplierInvoice", supplierInvoiceId);
                if (invoice.Status is SupplierInvoiceStatus.Draft or SupplierInvoiceStatus.Cancelled) throw new DomainException("INVOICE_NOT_ISSUED", "Only validated invoices can be paid.");
                if (Allocation.Exceeds(a.Amount, invoice.Balance)) throw new DomainException("ALLOCATION_TOO_LARGE", $"{invoice.Number}: amount exceeds the balance.", new Dictionary<string, object?> { ["number"] = invoice.Number, ["balance"] = invoice.Balance });
                invoice.ApplyPayment(a.Amount);
            }
            else
            {
                throw new DomainException("ALLOCATION_TARGET_REQUIRED", "Each allocation needs an invoice.");
            }

            payment.Allocations.Add(new PaymentAllocation { InvoiceId = a.InvoiceId, SupplierInvoiceId = a.SupplierInvoiceId, CreditNoteId = a.CreditNoteId, Amount = a.Amount });
        }
    }

    public async Task<PaymentDto> Handle(AllocatePayment c, CancellationToken ct)
    {
        var p = await db.Payments.Include(x => x.Allocations).FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("Payment", c.Id);
        EnsureCanHandle(p);
        if (p.Status == PaymentStatus.Cancelled) throw new DomainException("ALREADY_CANCELLED", "This payment is cancelled.");
        if (Allocation.Exceeds(c.Allocations.Sum(a => a.Amount), p.Unallocated)) throw new DomainException("ALLOCATION_EXCEEDS_REMAINDER", "Allocations exceed the unallocated amount of the payment.");
        var targets = c.Allocations.Select(a => a.InvoiceId ?? a.SupplierInvoiceId ?? a.CreditNoteId).ToList();
        if (targets.Distinct().Count() != targets.Count) throw new DomainException("ALLOCATION_DUPLICATE", "An invoice appears twice.");
        await ApplyAsync(p, c.Allocations, ct);
        audit.Record("PaymentAllocated", nameof(Payment), p.Id, new { p.Number, Allocations = c.Allocations.Select(a => new { Invoice = a.InvoiceId ?? a.SupplierInvoiceId, a.Amount }).ToList() });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetPayment(p.Id), ct);
    }

    public async Task<PaymentDto> Handle(RefundCustomer c, CancellationToken ct)
    {
        var credits = await db.CreditNotes.AsNoTracking()
            .Where(x => x.CustomerId == c.CustomerId && x.Status == CreditNoteStatus.Issued && x.TotalTtc - x.AllocatedAmount - x.RefundedAmount > 0
                && (c.CreditNoteId == null || x.Id == c.CreditNoteId))
            .OrderBy(x => x.DocumentDate).ThenBy(x => x.Number)
            .Select(x => new { x.Id, Available = x.TotalTtc - x.AllocatedAmount - x.RefundedAmount }).ToListAsync(ct);
        var available = credits.Sum(x => x.Available);
        if (Allocation.Exceeds(c.Amount, available))
        {
            throw new DomainException("REFUND_EXCEEDS_CREDIT", "The amount exceeds the customer's available credit.", new Dictionary<string, object?> { ["available"] = available });
        }

        // Oldest credit first; a single credit note takes the whole amount.
        var allocations = Allocation.Distribute(c.Amount, credits, x => x.Available)
            .Select(x => new AllocationInput(null, null, x.Amount, x.Document.Id)).ToList();

        // Cash leaves the drawer: the user's open session is required and records the cash out.
        Guid? session = null;
        if (c.Method == PaymentMethod.Cash)
        {
            session = await db.CashSessions.Where(s => s.Status == CashSessionStatus.Open && s.OpenedBy == user.UserId).OrderByDescending(s => s.OpenedAt).Select(s => (Guid?)s.Id).FirstOrDefaultAsync(ct)
                ?? throw new DomainException("CASH_SESSION_REQUIRED", "Open your cash session to refund in cash.");
        }

        var payment = await RecordAsync(new RecordPayment(PaymentDirection.Out, c.CustomerId, null, c.Method, c.Amount, c.PaymentDate, c.Reference, null, c.Notes, allocations,
            session, AutoAllocate: false), ct);
        audit.Record("CustomerRefunded", nameof(Payment), payment.Id, new { payment.Number, c.CustomerId, c.Amount, Method = c.Method.ToString(), CreditNotes = allocations.Select(a => a.CreditNoteId).ToList() });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetPayment(payment.Id), ct);
    }

    public async Task<PaymentDto> Handle(CancelPayment c, CancellationToken ct)
    {
        var p = await db.Payments.Include(x => x.Allocations).FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("Payment", c.Id);
        EnsureCanHandle(p);
        if (p.Status == PaymentStatus.Cancelled) throw new DomainException("ALREADY_CANCELLED", "This payment is already cancelled.");

        // Only cash went through the drawer: cancelling it needs a reverse movement in the same session, which a
        // closed session (counted and settled) can no longer take.
        var throughDrawer = p.Method == PaymentMethod.Cash && p.CashSessionId is not null;
        if (throughDrawer && await db.CashSessions.AnyAsync(s => s.Id == p.CashSessionId && s.Status == CashSessionStatus.Closed, ct))
        {
            throw new DomainException("PAYMENT_SESSION_CLOSED", "This cash payment belongs to a closed cash session and can no longer be cancelled: record a cash movement in the current session instead.");
        }

        foreach (var a in p.Allocations)
        {
            if (a.InvoiceId is { } iid)
            {
                var invoice = await db.Invoices.FirstAsync(i => i.Id == iid, ct);
                invoice.PaidAmount -= a.Amount;
                invoice.RefreshPaymentStatus();
            }
            else if (a.SupplierInvoiceId is { } sidv)
            {
                var invoice = await db.SupplierInvoices.FirstAsync(i => i.Id == sidv, ct);
                invoice.ApplyPayment(-a.Amount);
            }
            else if (a.CreditNoteId is { } cnid)
            {
                // A cancelled refund gives the customer its credit back.
                var credit = await db.CreditNotes.FirstAsync(x => x.Id == cnid, ct);
                credit.RefundedAmount -= a.Amount;
            }
        }

        if (throughDrawer && p.CashSessionId is { } session)
        {
            db.CashMovements.Add(new CashMovement
            {
                CashSessionId = session, PaymentId = p.Id, Type = CashMovementType.Refund, Amount = p.Direction == PaymentDirection.In ? -p.CashTotal : p.Amount,
                Reason = "Annulation " + p.Number, At = DateTime.UtcNow, UserId = user.UserId,
            });
        }

        p.Status = PaymentStatus.Cancelled;
        p.Notes = string.IsNullOrEmpty(p.Notes) ? c.Reason : p.Notes + " — " + c.Reason;
        audit.Record("PaymentCancelled", nameof(Payment), p.Id, new { p.Number, c.Reason });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetPayment(p.Id), ct);
    }
}
