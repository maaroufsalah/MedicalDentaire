using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Accounting;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Payments;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Deliveries;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Deliveries;

public sealed record RemittanceRow(Guid Id, string Number, DateOnly DocumentDate, DeliveryMode Mode, string? DriverName, string? CarrierName, CodRemittanceStatus Status,
    int Shipments, decimal ExpectedTotal, decimal FeesTotal, decimal RemittedTotal, decimal DifferenceTotal);

public sealed record RemittanceLineDto(Guid Id, Guid ShipmentId, string ShipmentNumber, DateOnly ScheduledDate, Guid CustomerId, string CustomerName, PaymentMethod? Method,
    string? CollectedReference, decimal Expected, decimal CarrierFee, decimal Remitted, decimal Difference, string? DifferenceReason, Guid? PaymentId, string? PaymentNumber);

public sealed record RemittanceDto(Guid Id, string Number, DateOnly DocumentDate, DeliveryMode Mode, Guid? DriverId, string? DriverName, Guid? CarrierId, string? CarrierName,
    CodRemittanceStatus Status, Guid? CashSessionId, string? CashSessionNumber, string? Reference, string? Notes, decimal ExpectedTotal, decimal FeesTotal, decimal RemittedTotal,
    decimal DifferenceTotal, DateTime? ValidatedAt, IReadOnlyList<RemittanceLineDto> Lines);

/// <summary>Delivered shipments with collected money not yet in a remittance, per driver or carrier (« fonds à remettre »).</summary>
public sealed record PendingRemittance(DeliveryMode Mode, Guid? DriverId, Guid? CarrierId, string Name, int Shipments, decimal Collected);

public sealed record RemittanceLineInput(Guid ShipmentId, decimal CarrierFee, decimal Remitted, string? DifferenceReason);

public sealed record ListRemittances(PageRequest Page, CodRemittanceStatus? Status, Guid? DriverId, Guid? CarrierId) : IQuery<PagedResult<RemittanceRow>>;
public sealed record GetRemittance(Guid Id) : IQuery<RemittanceDto>;
public sealed record ListPendingRemittances : IQuery<IReadOnlyList<PendingRemittance>>;

/// <summary>Draft remittance listing every delivered shipment of the driver (or carrier) whose collected money is not remitted yet.</summary>
public sealed record CreateRemittance(DeliveryMode Mode, Guid? DriverId, Guid? CarrierId) : ICommand<RemittanceDto>;
public sealed record SaveRemittance(Guid Id, DateOnly DocumentDate, Guid? CashSessionId, string? Reference, string? Notes, IReadOnlyList<RemittanceLineInput> Lines) : ICommand<RemittanceDto>;

/// <summary>Reconciliation: creates one customer payment per shipment (remitted + carrier fee), allocated to its invoices; the rest is a customer advance.</summary>
public sealed record ValidateRemittance(Guid Id) : ICommand<RemittanceDto>;
public sealed record CancelRemittance(Guid Id) : ICommand<RemittanceDto>;

internal sealed class CreateRemittanceValidator : AbstractValidator<CreateRemittance>
{
    public CreateRemittanceValidator()
    {
        RuleFor(x => x.Mode).IsInEnum();
        RuleFor(x => x).Must(x => x.Mode == DeliveryMode.Driver ? x.DriverId is not null && x.CarrierId is null : x.CarrierId is not null && x.DriverId is null)
            .WithErrorCode(ValidationCodes.ShipmentModeTarget).WithMessage("Choose the driver or the carrier.");
    }
}

internal sealed class SaveRemittanceValidator : AbstractValidator<SaveRemittance>
{
    public SaveRemittanceValidator()
    {
        RuleFor(x => x.Reference).MaximumLength(100);
        RuleFor(x => x.Notes).MaximumLength(1000);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(l =>
        {
            l.RuleFor(x => x.ShipmentId).NotEmpty();
            l.RuleFor(x => x.CarrierFee).GreaterThanOrEqualTo(0);
            l.RuleFor(x => x.Remitted).GreaterThanOrEqualTo(0);
            l.RuleFor(x => x.DifferenceReason).MaximumLength(300);
        });
        RuleFor(x => x.Lines).Must(l => l.Select(x => x.ShipmentId).Distinct().Count() == l.Count)
            .WithErrorCode(ValidationCodes.DuplicateEntries).WithMessage("A shipment appears twice.");
    }
}

internal sealed class RemittanceHandlers(IAppDbContext db, INumberSequence numbers, IAuditTrail audit, ICurrentUser user, PaymentHandlers payments)
    : IQueryHandler<ListRemittances, PagedResult<RemittanceRow>>, IQueryHandler<GetRemittance, RemittanceDto>, IQueryHandler<ListPendingRemittances, IReadOnlyList<PendingRemittance>>,
        ICommandHandler<CreateRemittance, RemittanceDto>, ICommandHandler<SaveRemittance, RemittanceDto>, ICommandHandler<ValidateRemittance, RemittanceDto>,
        ICommandHandler<CancelRemittance, RemittanceDto>
{
    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    public Task<PagedResult<RemittanceRow>> Handle(ListRemittances q, CancellationToken ct)
    {
        var src = db.CodRemittances.AsNoTracking();
        if (q.Status is { } s) src = src.Where(r => r.Status == s);
        if (q.DriverId is { } d) src = src.Where(r => r.DriverId == d);
        if (q.CarrierId is { } c) src = src.Where(r => r.CarrierId == c);
        if (q.Page.Like is { } like) src = src.Where(r => EF.Functions.ILike(r.Number, like) || (r.Reference != null && EF.Functions.ILike(r.Reference, like)));
        return src.OrderByDescending(r => r.DocumentDate).ThenByDescending(r => r.Number)
            .Select(r => new RemittanceRow(r.Id, r.Number, r.DocumentDate, r.Mode,
                db.Users.Where(u => u.Id == r.DriverId).Select(u => u.FullName).FirstOrDefault(),
                db.Carriers.Where(k => k.Id == r.CarrierId).Select(k => k.Name).FirstOrDefault(),
                r.Status, r.Lines.Count, r.ExpectedTotal, r.FeesTotal, r.RemittedTotal, r.DifferenceTotal))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<RemittanceDto> Handle(GetRemittance q, CancellationToken ct)
    {
        var r = await db.CodRemittances.AsNoTracking().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == q.Id, ct) ?? throw new NotFoundException("CodRemittance", q.Id);
        var driver = r.DriverId is { } did ? await db.Users.AsNoTracking().Where(u => u.Id == did).Select(u => u.FullName).FirstOrDefaultAsync(ct) : null;
        var carrier = r.CarrierId is { } cid ? await db.Carriers.AsNoTracking().IgnoreQueryFilters([QueryFilters.SoftDelete]).Where(k => k.Id == cid).Select(k => k.Name).FirstOrDefaultAsync(ct) : null;
        var session = r.CashSessionId is { } sid ? await db.CashSessions.AsNoTracking().Where(s => s.Id == sid).Select(s => s.Number).FirstOrDefaultAsync(ct) : null;
        var shipmentIds = r.Lines.Select(l => l.ShipmentId).ToList();
        var shipments = await (from s in db.Shipments.AsNoTracking()
                               where shipmentIds.Contains(s.Id)
                               join c in db.Customers on s.CustomerId equals c.Id
                               select new { s.Id, s.Number, s.ScheduledDate, s.CustomerId, Customer = c.Name, s.CollectedMethod, s.CollectedReference }).ToDictionaryAsync(s => s.Id, ct);
        var paymentIds = r.Lines.Where(l => l.PaymentId != null).Select(l => l.PaymentId!.Value).ToList();
        var paymentNumbers = await db.Payments.AsNoTracking().Where(p => paymentIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id, p => p.Number, ct);
        return new RemittanceDto(r.Id, r.Number, r.DocumentDate, r.Mode, r.DriverId, driver, r.CarrierId, carrier, r.Status, r.CashSessionId, session, r.Reference, r.Notes,
            r.ExpectedTotal, r.FeesTotal, r.RemittedTotal, r.DifferenceTotal, r.ValidatedAt,
            r.Lines.Select(l =>
            {
                var s = shipments[l.ShipmentId];
                return new RemittanceLineDto(l.Id, l.ShipmentId, s.Number, s.ScheduledDate, s.CustomerId, s.Customer, s.CollectedMethod, s.CollectedReference, l.Expected,
                    l.CarrierFee, l.Remitted, l.Difference, l.DifferenceReason, l.PaymentId, l.PaymentId is { } pid ? paymentNumbers.GetValueOrDefault(pid) : null);
            }).OrderBy(l => l.ScheduledDate).ThenBy(l => l.ShipmentNumber).ToList());
    }

    /// <summary>Delivered, money collected, not listed by a draft or validated remittance.</summary>
    private IQueryable<Shipment> Unremitted() =>
        db.Shipments.Where(s => s.Status == ShipmentStatus.Delivered && s.CollectedAmount > 0
            && (s.CodRemittanceId == null || db.CodRemittances.Any(r => r.Id == s.CodRemittanceId && r.Status == CodRemittanceStatus.Cancelled)));

    public async Task<IReadOnlyList<PendingRemittance>> Handle(ListPendingRemittances q, CancellationToken ct)
    {
        var rows = await Unremitted().AsNoTracking()
            .GroupBy(s => new { s.Mode, s.DriverId, s.CarrierId })
            .Select(g => new { g.Key.Mode, g.Key.DriverId, g.Key.CarrierId, Count = g.Count(), Collected = g.Sum(s => s.CollectedAmount ?? 0) }).ToListAsync(ct);
        var driverIds = rows.Where(r => r.DriverId != null).Select(r => r.DriverId!.Value).ToList();
        var carrierIds = rows.Where(r => r.CarrierId != null).Select(r => r.CarrierId!.Value).ToList();
        var names = await db.Users.AsNoTracking().Where(u => driverIds.Contains(u.Id)).Select(u => new { u.Id, Name = u.FullName })
            .Concat(db.Carriers.AsNoTracking().IgnoreQueryFilters([QueryFilters.SoftDelete]).Where(k => carrierIds.Contains(k.Id)).Select(k => new { k.Id, k.Name }))
            .ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        return rows.Where(r => (r.Mode == DeliveryMode.Driver ? r.DriverId : r.CarrierId) != null)
            .Select(r => new PendingRemittance(r.Mode, r.DriverId, r.CarrierId, names.GetValueOrDefault((r.DriverId ?? r.CarrierId)!.Value) ?? "", r.Count, r.Collected))
            .OrderBy(r => r.Mode).ThenBy(r => r.Name).ToList();
    }

    public async Task<RemittanceDto> Handle(CreateRemittance c, CancellationToken ct)
    {
        var src = Unremitted().Where(s => s.Mode == c.Mode);
        src = c.Mode == DeliveryMode.Driver ? src.Where(s => s.DriverId == c.DriverId) : src.Where(s => s.CarrierId == c.CarrierId);
        var shipments = await src.OrderBy(s => s.ScheduledDate).ThenBy(s => s.Number).ToListAsync(ct);
        if (shipments.Count == 0) throw new DomainException("NOTHING_TO_REMIT", "No collected money waits for a remittance.");
        var carrier = c.CarrierId is { } cid ? await db.Carriers.IgnoreQueryFilters([QueryFilters.SoftDelete]).FirstAsync(k => k.Id == cid, ct) : null;
        var remittance = new CodRemittance
        {
            Number = await numbers.NextAsync(DocumentType.CodRemittance, Today, ct), DocumentDate = Today, Mode = c.Mode, DriverId = c.DriverId, CarrierId = c.CarrierId,
        };
        foreach (var s in shipments)
        {
            // The carrier keeps its delivery fee and its cash-on-delivery commission out of what it collected.
            var fee = carrier is null ? 0 : Money.Round(s.DeliveryFee + carrier.CodCommission(s.ToRemit));
            remittance.Lines.Add(new CodRemittanceLine { ShipmentId = s.Id, Expected = s.ToRemit, CarrierFee = fee, Remitted = Math.Max(0, s.ToRemit - fee) });
            s.CodRemittanceId = remittance.Id;
        }

        remittance.Recalculate();
        db.CodRemittances.Add(remittance);
        audit.Record("CodRemittanceCreated", nameof(CodRemittance), remittance.Id, new { remittance.Number, remittance.ExpectedTotal, Shipments = shipments.Count });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetRemittance(remittance.Id), ct);
    }

    private async Task<CodRemittance> DraftAsync(Guid id, CancellationToken ct)
    {
        var r = await db.CodRemittances.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("CodRemittance", id);
        r.EnsureDraft();
        return r;
    }

    public async Task<RemittanceDto> Handle(SaveRemittance c, CancellationToken ct)
    {
        var r = await DraftAsync(c.Id, ct);
        if (c.CashSessionId is { } sid && !await db.CashSessions.AnyAsync(s => s.Id == sid && s.Status == CashSessionStatus.Open, ct))
        {
            throw new DomainException("CASH_SESSION_CLOSED", "This cash session is closed.");
        }

        r.DocumentDate = c.DocumentDate;
        r.CashSessionId = c.CashSessionId;
        r.Reference = string.IsNullOrWhiteSpace(c.Reference) ? null : c.Reference.Trim();
        r.Notes = string.IsNullOrWhiteSpace(c.Notes) ? null : c.Notes.Trim();

        // Removed lines free their shipment for a later remittance; new lines must be unremitted shipments of the same driver/carrier.
        var keep = c.Lines.Select(l => l.ShipmentId).ToHashSet();
        var removed = r.Lines.Where(l => !keep.Contains(l.ShipmentId)).ToList();
        var removedIds = removed.Select(l => l.ShipmentId).ToList();
        foreach (var s in await db.Shipments.Where(s => removedIds.Contains(s.Id)).ToListAsync(ct)) s.CodRemittanceId = null;
        foreach (var line in removed) r.Lines.Remove(line);

        var addedIds = c.Lines.Select(l => l.ShipmentId).Where(id => r.Lines.All(l => l.ShipmentId != id)).ToList();
        var added = await Unremitted().Where(s => addedIds.Contains(s.Id) && s.Mode == r.Mode && s.DriverId == r.DriverId && s.CarrierId == r.CarrierId).ToListAsync(ct);
        if (added.Count != addedIds.Count) throw new DomainException("SHIPMENT_NOT_REMITTABLE", "A shipment cannot be added to this remittance.");
        foreach (var s in added)
        {
            s.CodRemittanceId = r.Id;
            r.Lines.Add(new CodRemittanceLine { ShipmentId = s.Id, Expected = s.ToRemit });
        }

        foreach (var input in c.Lines)
        {
            var line = r.Lines.First(l => l.ShipmentId == input.ShipmentId);
            line.CarrierFee = Money.Round(input.CarrierFee);
            line.Remitted = Money.Round(input.Remitted);
            line.DifferenceReason = string.IsNullOrWhiteSpace(input.DifferenceReason) ? null : input.DifferenceReason.Trim();
        }

        r.Recalculate();
        await db.SaveChangesAsync(ct);
        return await Handle(new GetRemittance(r.Id), ct);
    }

    public async Task<RemittanceDto> Handle(ValidateRemittance c, CancellationToken ct)
    {
        var r = await DraftAsync(c.Id, ct);
        r.Validate(user.UserId, DateTime.UtcNow);
        if (r.CashSessionId is { } sid && !await db.CashSessions.AnyAsync(s => s.Id == sid && s.Status == CashSessionStatus.Open, ct))
        {
            throw new DomainException("CASH_SESSION_CLOSED", "This cash session is closed.");
        }

        var shipmentIds = r.Lines.Select(l => l.ShipmentId).ToList();
        var shipments = await db.Shipments.Include(s => s.DeliveryNotes).Where(s => shipmentIds.Contains(s.Id)).ToDictionaryAsync(s => s.Id, ct);
        var settings = await AccountingSettingsLoader.LoadAsync(db, ct);
        foreach (var line in r.Lines)
        {
            // What the customer paid and we can trace: the money handed over plus what the carrier kept as its fee.
            // A shortfall (écart) stays on the customer's balance until it is explained and settled.
            var cash = Money.Round(line.Remitted + line.CarrierFee);
            if (cash <= 0) continue;
            var s = shipments[line.ShipmentId];
            var method = r.Mode == DeliveryMode.Carrier ? PaymentMethod.CashOnDelivery : s.CollectedMethod ?? PaymentMethod.Cash;
            var noteIds = s.DeliveryNotes.Select(n => n.DeliveryNoteId).ToList();

            // Droit de timbre (D71): money a driver collects in cash, or a carrier collects at the door (contre-remboursement,
            // paid in cash by the customer), is a cash payment exactly like one at the counter. When the duty is charged to the
            // customer the cash includes it, so only the rest settles invoices; when the company bears it, all the cash does.
            var (amount, duty) = method is PaymentMethod.Cash or PaymentMethod.CashOnDelivery ? settings.SplitCash(cash) : (cash, 0m);

            // Oldest open invoice of the shipment first; without an issued invoice the money is a customer advance (« Affecter » later).
            var open = await db.Invoices.Where(i => i.CustomerId == s.CustomerId && (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid)
                    && i.Lines.Any(l => l.ShipmentId == s.Id || (l.DeliveryNoteLineId != null && db.DeliveryNoteLines.Any(dl => dl.Id == l.DeliveryNoteLineId && noteIds.Contains(dl.DeliveryNoteId)))))
                .OrderBy(i => i.DueDate ?? i.DocumentDate).ThenBy(i => i.Number).Select(i => new { i.Id, Balance = i.TotalTtc - i.PaidAmount - i.CreditedAmount }).ToListAsync(ct);
            var left = amount;
            var allocations = new List<AllocationInput>();
            foreach (var invoice in open.Where(i => i.Balance > 0))
            {
                if (left <= 0) break;
                var take = Math.Min(left, invoice.Balance);
                allocations.Add(new AllocationInput(invoice.Id, null, take));
                left -= take;
            }

            var reference = method == PaymentMethod.Cheque ? s.CollectedReference : r.Mode == DeliveryMode.Carrier ? r.Reference ?? r.Number : r.Number;
            var payment = await payments.RecordAsync(new RecordPayment(PaymentDirection.In, s.CustomerId, null, method, amount, r.DocumentDate, reference, null,
                $"{r.Number} — {s.Number}", allocations, method == PaymentMethod.Cash ? r.CashSessionId : null, AutoAllocate: false, WithoutStampDuty: true), ct,
                (duty, settings.StampDutyChargedToCustomer));

            // Collected on the road, not a counter sale.
            foreach (var movement in db.CashMovements.Local.Where(m => m.PaymentId == payment.Id)) movement.Type = CashMovementType.Collection;
            line.PaymentId = payment.Id;
        }

        audit.Record("CodRemittanceValidated", nameof(CodRemittance), r.Id, new { r.Number, r.ExpectedTotal, r.FeesTotal, r.RemittedTotal, r.DifferenceTotal });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetRemittance(r.Id), ct);
    }

    public async Task<RemittanceDto> Handle(CancelRemittance c, CancellationToken ct)
    {
        var r = await DraftAsync(c.Id, ct);
        r.Cancel();
        var ids = r.Lines.Select(l => l.ShipmentId).ToList();
        foreach (var s in await db.Shipments.Where(s => ids.Contains(s.Id)).ToListAsync(ct)) s.CodRemittanceId = null;
        audit.Record("CodRemittanceCancelled", nameof(CodRemittance), r.Id, new { r.Number });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetRemittance(r.Id), ct);
    }
}
