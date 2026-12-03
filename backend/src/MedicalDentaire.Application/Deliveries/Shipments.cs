using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Accounting;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Purchasing;
using MedicalDentaire.Application.Sales;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Application.Stock;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Deliveries;
using MedicalDentaire.Domain.Partners;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Deliveries;

public sealed record ShipmentRow(Guid Id, string Number, DateOnly ScheduledDate, TimeSlot TimeSlot, int RouteOrder, Guid CustomerId, string CustomerName, string City,
    DeliveryMode Mode, string? DriverName, string? CarrierName, ShipmentStatus Status, int Parcels, decimal CodAmount, decimal? CollectedAmount, bool Late, bool CodPending,
    string DeliveryNoteNumbers);

public sealed record ShipmentNoteDto(Guid Id, string Number, DateOnly DeliveryDate, DeliveryStatus Status, string OrderNumber, bool Invoiced);
public sealed record ShipmentInvoiceDto(Guid Id, string Number, InvoiceStatus Status, decimal TotalTtc, decimal Balance);
public sealed record ShipmentHistoryDto(ShipmentStatus Status, DateTime At, string? UserName, string? Note);

public sealed record ShipmentDto(Guid Id, string Number, Guid CustomerId, string CustomerName, ShipmentStatus Status, DeliveryMode Mode, Guid? DriverId, string? DriverName,
    Guid? CarrierId, string? CarrierName, string? TrackingNumber, string? TrackingUrl, string AddressLine1, string? AddressLine2, string City, string? PostalCode,
    string? ContactName, string? ContactPhone, DateOnly ScheduledDate, TimeSlot TimeSlot, int RouteOrder, int Parcels, decimal? WeightKg, decimal DeliveryFee, bool FeeBillable,
    Guid? FeeInvoiceId, string? FeeInvoiceNumber, decimal CodAmount, decimal SuggestedCodAmount, decimal? CollectedAmount, PaymentMethod? CollectedMethod, string? CollectedReference,
    string? ReceiverName, Guid? SignatureFileId, Guid? PhotoFileId, DateTime? DeliveredAt, string? FailureReason, Guid? CodRemittanceId, string? CodRemittanceNumber,
    CodRemittanceStatus? CodRemittanceStatus, string? Notes, bool Late, IReadOnlyList<ShipmentStatus> NextStatuses, IReadOnlyList<ShipmentNoteDto> DeliveryNotes,
    IReadOnlyList<ShipmentInvoiceDto> Invoices, IReadOnlyList<ShipmentHistoryDto> History);

public sealed record ShipmentPrefill(Guid CustomerId, string CustomerName, string AddressLine1, string? AddressLine2, string City, string? PostalCode, string? ContactName,
    string? ContactPhone, decimal SuggestedCodAmount, IReadOnlyList<ShipmentNoteDto> DeliveryNotes);

public sealed record ShippableNoteRow(Guid Id, string Number, DateOnly DeliveryDate, Guid CustomerId, string CustomerName, string OrderNumber, bool Invoiced);

public sealed record DriverStop(Guid Id, string Number, int RouteOrder, ShipmentStatus Status, TimeSlot TimeSlot, DateOnly ScheduledDate, string CustomerName,
    string AddressLine1, string? AddressLine2, string City, string? ContactName, string? ContactPhone, int Parcels, decimal CodAmount, decimal? CollectedAmount,
    PaymentMethod? CollectedMethod, string? Notes, string DeliveryNoteNumbers);

public sealed record DriverRoute(DateOnly Date, IReadOnlyList<DriverStop> Stops, int Parcels, decimal CodTotal, decimal CollectedTotal);

public sealed record ShipmentInput(DeliveryMode Mode, Guid? DriverId, Guid? CarrierId, string? TrackingNumber, string AddressLine1, string? AddressLine2, string City,
    string? PostalCode, string? ContactName, string? ContactPhone, DateOnly ScheduledDate, TimeSlot TimeSlot, int Parcels, decimal? WeightKg, decimal DeliveryFee,
    bool FeeBillable, decimal? CodAmount, string? Notes);

public sealed record ListShipments(PageRequest Page, ShipmentStatus? Status, DateOnly? From, DateOnly? To, Guid? CustomerId, Guid? DriverId, Guid? CarrierId,
    bool? Late, bool? CodPending) : IQuery<PagedResult<ShipmentRow>>;

/// <summary><paramref name="AsDriver"/>: the caller only sees a shipment assigned to him.</summary>
public sealed record GetShipment(Guid Id, bool AsDriver = false) : IQuery<ShipmentDto>;
public sealed record GetShipmentPrefill(IReadOnlyList<Guid> DeliveryNoteIds) : IQuery<ShipmentPrefill>;
public sealed record ListShippableDeliveryNotes(PageRequest Page, Guid? CustomerId) : IQuery<PagedResult<ShippableNoteRow>>;
public sealed record ListDrivers : IQuery<IReadOnlyList<Option>>;
public sealed record GetMyRoute(DateOnly? Date) : IQuery<DriverRoute>;

public sealed record CreateShipment(IReadOnlyList<Guid> DeliveryNoteIds, ShipmentInput Shipment) : ICommand<ShipmentDto>;
public sealed record UpdateShipment(Guid Id, ShipmentInput Shipment) : ICommand<ShipmentDto>;
public sealed record ChangeShipmentStatus(Guid Id, ShipmentStatus Target, string? Note, bool AsDriver = false) : ICommand<ShipmentDto>;

/// <summary>Proof of delivery (receiver name + drawn signature or photo) and the money collected.</summary>
public sealed record DeliverShipment(Guid Id, string? ReceiverName, Guid? SignatureFileId, Guid? PhotoFileId, decimal? CollectedAmount, PaymentMethod? CollectedMethod,
    string? CollectedReference, string? Note, bool AsDriver = false) : ICommand<ShipmentDto>;

/// <summary>Failed shipment back in the warehouse: same lots/serials back into stock, order reopened, draft credit note if invoiced.</summary>
public sealed record ReturnShipment(Guid Id, string? Note) : ICommand<ShipmentDto>;

/// <summary>Billable fee whose delivery notes are already invoiced: separate draft invoice with the fee line (D64).</summary>
public sealed record InvoiceShipmentFee(Guid Id) : ICommand<ShipmentDto>;
public sealed record ReorderRoute(IReadOnlyList<Guid> ShipmentIds) : ICommand<Unit>;
public sealed record RefreshShipmentTracking(Guid Id) : ICommand<ShipmentDto>;

internal sealed class ShipmentInputValidator : AbstractValidator<ShipmentInput>
{
    public ShipmentInputValidator()
    {
        RuleFor(x => x.Mode).IsInEnum();
        RuleFor(x => x.TimeSlot).IsInEnum();
        RuleFor(x => x).Must(x => x.Mode == DeliveryMode.Driver ? x.CarrierId is null : x.DriverId is null)
            .WithErrorCode(ValidationCodes.ShipmentModeTarget).WithMessage("A shipment goes with a driver or with a carrier, not both.");
        RuleFor(x => x.TrackingNumber).MaximumLength(80);
        RuleFor(x => x.AddressLine1).NotEmpty().MaximumLength(200);
        RuleFor(x => x.AddressLine2).MaximumLength(200);
        RuleFor(x => x.City).NotEmpty().MaximumLength(100);
        RuleFor(x => x.PostalCode).MaximumLength(20);
        RuleFor(x => x.ContactName).MaximumLength(120);
        RuleFor(x => x.ContactPhone).MaximumLength(40).Phone();
        RuleFor(x => x.Parcels).InclusiveBetween(0, 999);
        RuleFor(x => x.WeightKg).GreaterThanOrEqualTo(0).LessThan(100000);
        RuleFor(x => x.DeliveryFee).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CodAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Notes).MaximumLength(1000);
    }
}

internal sealed class CreateShipmentValidator : AbstractValidator<CreateShipment>
{
    public CreateShipmentValidator()
    {
        RuleFor(x => x.DeliveryNoteIds).NotEmpty();
        RuleFor(x => x.Shipment).SetValidator(new ShipmentInputValidator());
    }
}

internal sealed class UpdateShipmentValidator : AbstractValidator<UpdateShipment>
{
    public UpdateShipmentValidator() => RuleFor(x => x.Shipment).SetValidator(new ShipmentInputValidator());
}

internal sealed class ChangeShipmentStatusValidator : AbstractValidator<ChangeShipmentStatus>
{
    public ChangeShipmentStatusValidator()
    {
        RuleFor(x => x.Target).IsInEnum();
        RuleFor(x => x.Note).MaximumLength(300);
        RuleFor(x => x.Note).NotEmpty().When(x => x.Target == ShipmentStatus.Failed);
    }
}

internal sealed class DeliverShipmentValidator : AbstractValidator<DeliverShipment>
{
    public DeliverShipmentValidator()
    {
        RuleFor(x => x.ReceiverName).MaximumLength(120);
        RuleFor(x => x.CollectedAmount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.CollectedMethod).Must(m => m is null or PaymentMethod.Cash or PaymentMethod.Cheque or PaymentMethod.CashOnDelivery)
            .WithErrorCode(ValidationCodes.CollectMethod).WithMessage("Collected in cash or by cheque.");
        RuleFor(x => x.CollectedReference).MaximumLength(100);
        RuleFor(x => x.CollectedReference).NotEmpty().When(x => x.CollectedMethod == PaymentMethod.Cheque && x.CollectedAmount > 0)
            .WithErrorCode(ValidationCodes.PaymentReferenceRequired).WithMessage("Cheque number is required.");
        RuleFor(x => x.Note).MaximumLength(300);
    }
}

internal sealed class ReturnShipmentValidator : AbstractValidator<ReturnShipment>
{
    public ReturnShipmentValidator() => RuleFor(x => x.Note).MaximumLength(300);
}

internal sealed class ShipmentHandlers(IAppDbContext db, INumberSequence numbers, IAuditTrail audit, ICurrentUser user, IStockEngine stock, ICarrierAdapters adapters,
    InvoicingHandlers invoicing)
    : IQueryHandler<ListShipments, PagedResult<ShipmentRow>>, IQueryHandler<GetShipment, ShipmentDto>, IQueryHandler<GetShipmentPrefill, ShipmentPrefill>,
        IQueryHandler<ListShippableDeliveryNotes, PagedResult<ShippableNoteRow>>, IQueryHandler<ListDrivers, IReadOnlyList<Option>>, IQueryHandler<GetMyRoute, DriverRoute>,
        ICommandHandler<CreateShipment, ShipmentDto>, ICommandHandler<UpdateShipment, ShipmentDto>, ICommandHandler<ChangeShipmentStatus, ShipmentDto>,
        ICommandHandler<DeliverShipment, ShipmentDto>, ICommandHandler<ReturnShipment, ShipmentDto>, ICommandHandler<InvoiceShipmentFee, ShipmentDto>,
        ICommandHandler<ReorderRoute, Unit>, ICommandHandler<RefreshShipmentTracking, ShipmentDto>
{
    internal static readonly ShipmentStatus[] Open = [ShipmentStatus.ToPrepare, ShipmentStatus.Ready, ShipmentStatus.InTransit];
    private static readonly ShipmentStatus[] Inactive = [ShipmentStatus.Cancelled, ShipmentStatus.Returned];

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    // ---------- Queries ----------

    public async Task<PagedResult<ShipmentRow>> Handle(ListShipments q, CancellationToken ct)
    {
        var today = Today;
        var src = db.Shipments.AsNoTracking();
        if (q.Status is { } s) src = src.Where(x => x.Status == s);
        if (q.From is { } from) src = src.Where(x => x.ScheduledDate >= from);
        if (q.To is { } to) src = src.Where(x => x.ScheduledDate <= to);
        if (q.CustomerId is { } c) src = src.Where(x => x.CustomerId == c);
        if (q.DriverId is { } d) src = src.Where(x => x.DriverId == d);
        if (q.CarrierId is { } ca) src = src.Where(x => x.CarrierId == ca);
        if (q.Late == true) src = src.Where(x => Open.Contains(x.Status) && x.ScheduledDate < today);
        if (q.CodPending == true) src = src.Where(CodPendingFilter(db));
        if (q.Page.Like is { } like)
        {
            src = src.Where(x => EF.Functions.ILike(x.Number, like) || EF.Functions.ILike(x.City, like) || (x.TrackingNumber != null && EF.Functions.ILike(x.TrackingNumber, like))
                || db.Customers.Any(cu => cu.Id == x.CustomerId && EF.Functions.ILike(cu.Name, like))
                || x.DeliveryNotes.Any(n => db.DeliveryNotes.Any(dn => dn.Id == n.DeliveryNoteId && EF.Functions.ILike(dn.Number, like))));
        }

        var page = await (from x in src
                join cu in db.Customers on x.CustomerId equals cu.Id
                orderby x.ScheduledDate descending, x.RouteOrder, x.Number descending
                select new ShipmentRow(x.Id, x.Number, x.ScheduledDate, x.TimeSlot, x.RouteOrder, x.CustomerId, cu.Name, x.City, x.Mode,
                    db.Users.Where(u => u.Id == x.DriverId).Select(u => u.FullName).FirstOrDefault(),
                    db.Carriers.Where(k => k.Id == x.CarrierId).Select(k => k.Name).FirstOrDefault(),
                    x.Status, x.Parcels, x.CodAmount, x.CollectedAmount, Open.Contains(x.Status) && x.ScheduledDate < today,
                    x.Status == ShipmentStatus.Delivered && x.CollectedAmount > 0
                        && (x.CodRemittanceId == null || !db.CodRemittances.Any(r => r.Id == x.CodRemittanceId && r.Status == CodRemittanceStatus.Validated)),
                    ""))
            .ToPageAsync(q.Page, ct);
        var numbers = await NoteNumbersAsync(page.Items.Select(r => r.Id).ToList(), ct);
        return page with { Items = page.Items.Select(r => r with { DeliveryNoteNumbers = numbers.GetValueOrDefault(r.Id) ?? "" }).ToList() };
    }

    /// <summary>Delivery note numbers per shipment, "BL-1, BL-2".</summary>
    private async Task<Dictionary<Guid, string>> NoteNumbersAsync(List<Guid> shipmentIds, CancellationToken ct) =>
        (await (from n in db.ShipmentDeliveryNotes.AsNoTracking()
                where shipmentIds.Contains(n.ShipmentId)
                join d in db.DeliveryNotes on n.DeliveryNoteId equals d.Id
                select new { n.ShipmentId, d.Number }).ToListAsync(ct))
        .GroupBy(x => x.ShipmentId).ToDictionary(g => g.Key, g => string.Join(", ", g.Select(x => x.Number).Order()));

    /// <summary>Delivered with money collected and not yet in a validated remittance.</summary>
    internal static System.Linq.Expressions.Expression<Func<Shipment, bool>> CodPendingFilter(IAppDbContext db) =>
        x => x.Status == ShipmentStatus.Delivered && x.CollectedAmount > 0
             && (x.CodRemittanceId == null || !db.CodRemittances.Any(r => r.Id == x.CodRemittanceId && r.Status == CodRemittanceStatus.Validated));

    public async Task<ShipmentDto> Handle(GetShipment q, CancellationToken ct)
    {
        var x = await db.Shipments.AsNoTracking().Include(s => s.DeliveryNotes).Include(s => s.History).FirstOrDefaultAsync(s => s.Id == q.Id, ct)
            ?? throw new NotFoundException("Shipment", q.Id);
        if (q.AsDriver && x.DriverId != user.UserId) throw new NotFoundException("Shipment", q.Id);
        var customer = await db.Customers.AsNoTracking().Where(c => c.Id == x.CustomerId).Select(c => c.Name).FirstAsync(ct);
        var userIds = x.History.Where(h => h.UserId != null).Select(h => h.UserId!.Value).Append(x.DriverId ?? Guid.Empty).Distinct().ToList();
        var users = await db.Users.AsNoTracking().Where(u => userIds.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.FullName, ct);
        var carrier = x.CarrierId is { } cid ? await db.Carriers.AsNoTracking().IgnoreQueryFilters([QueryFilters.SoftDelete]).FirstOrDefaultAsync(c => c.Id == cid, ct) : null;
        var notes = await NotesAsync(x.DeliveryNotes.Select(n => n.DeliveryNoteId).ToList(), ct);
        var invoices = q.AsDriver ? [] : await InvoicesAsync(x.Id, x.DeliveryNotes.Select(n => n.DeliveryNoteId).ToList(), ct);
        var fee = await db.InvoiceLines.AsNoTracking().Where(l => l.ShipmentId == x.Id)
            .Join(db.Invoices.Where(i => i.Status != InvoiceStatus.Cancelled), l => l.InvoiceId, i => i.Id, (l, i) => new { i.Id, i.Number }).FirstOrDefaultAsync(ct);
        var remittance = x.CodRemittanceId is { } rid ? await db.CodRemittances.AsNoTracking().Where(r => r.Id == rid).Select(r => new { r.Number, r.Status }).FirstOrDefaultAsync(ct) : null;
        var suggested = await CodCalculator.SuggestedAsync(db, x.DeliveryNotes.Select(n => n.DeliveryNoteId).ToList(), x.DeliveryFee, x.FeeBillable, x.Id, ct);
        var next = Enum.GetValues<ShipmentStatus>().Where(x.CanMoveTo).ToList();
        return new ShipmentDto(x.Id, x.Number, x.CustomerId, customer, x.Status, x.Mode, x.DriverId, x.DriverId is { } did ? users.GetValueOrDefault(did) : null,
            x.CarrierId, carrier?.Name, x.TrackingNumber, carrier?.TrackingUrl(x.TrackingNumber), x.AddressLine1, x.AddressLine2, x.City, x.PostalCode, x.ContactName,
            x.ContactPhone, x.ScheduledDate, x.TimeSlot, x.RouteOrder, x.Parcels, x.WeightKg, x.DeliveryFee, x.FeeBillable, fee?.Id, fee?.Number, x.CodAmount, suggested,
            x.CollectedAmount, x.CollectedMethod, x.CollectedReference, x.ReceiverName, x.SignatureFileId, x.PhotoFileId, x.DeliveredAt, x.FailureReason, x.CodRemittanceId,
            remittance?.Number, remittance?.Status, x.Notes, Open.Contains(x.Status) && x.ScheduledDate < Today, next, notes, invoices,
            x.History.OrderBy(h => h.At).Select(h => new ShipmentHistoryDto(h.Status, h.At, h.UserId is { } u ? users.GetValueOrDefault(u) : null, h.Note)).ToList());
    }

    private Task<List<ShipmentNoteDto>> NotesAsync(List<Guid> ids, CancellationToken ct) =>
        db.DeliveryNotes.AsNoTracking().Where(d => ids.Contains(d.Id)).OrderBy(d => d.Number)
            .Select(d => new ShipmentNoteDto(d.Id, d.Number, d.DeliveryDate, d.Status, d.SalesOrder!.Number, d.Lines.All(l => l.InvoicedQuantity >= l.Quantity)))
            .ToListAsync(ct);

    /// <summary>Invoices behind the shipment: those of its delivery notes, plus a separate fee invoice.</summary>
    private Task<List<ShipmentInvoiceDto>> InvoicesAsync(Guid shipmentId, List<Guid> noteIds, CancellationToken ct) =>
        db.Invoices.AsNoTracking()
            .Where(i => i.Status != InvoiceStatus.Cancelled && i.Lines.Any(l => l.ShipmentId == shipmentId
                || (l.DeliveryNoteLineId != null && db.DeliveryNoteLines.Any(dl => dl.Id == l.DeliveryNoteLineId && noteIds.Contains(dl.DeliveryNoteId)))))
            .OrderBy(i => i.DocumentDate).ThenBy(i => i.Number)
            .Select(i => new ShipmentInvoiceDto(i.Id, i.Number, i.Status, i.TotalTtc, i.Status == InvoiceStatus.Draft ? 0 : i.TotalTtc - i.PaidAmount - i.CreditedAmount))
            .ToListAsync(ct);

    public async Task<ShipmentPrefill> Handle(GetShipmentPrefill q, CancellationToken ct)
    {
        if (q.DeliveryNoteIds.Count == 0) throw new DomainException("DELIVERY_NOTES_REQUIRED", "Select at least one delivery note.");
        var notes = await ShippableAsync(q.DeliveryNoteIds, null, ct);
        var customerId = notes[0].CustomerId;
        var c = await db.Customers.AsNoTracking().Where(x => x.Id == customerId)
            .Select(x => new
            {
                x.Name, x.Phone, x.City,
                Address = x.Addresses.OrderBy(a => a.Kind == AddressKind.Shipping ? 0 : a.Kind == AddressKind.Billing ? 1 : 2)
                    .Select(a => new { a.Line1, a.Line2, a.City, a.PostalCode }).FirstOrDefault(),
                Contact = x.Contacts.OrderBy(k => k.Phone == null ? 1 : 0).Select(k => new { k.Name, k.Phone }).FirstOrDefault(),
            }).FirstAsync(ct);
        var suggested = await CodCalculator.SuggestedAsync(db, q.DeliveryNoteIds, 0, false, null, ct);
        return new ShipmentPrefill(customerId, c.Name, c.Address?.Line1 ?? "", c.Address?.Line2, c.Address?.City ?? c.City ?? "", c.Address?.PostalCode,
            c.Contact?.Name, c.Contact?.Phone ?? c.Phone, suggested, await NotesAsync(q.DeliveryNoteIds.ToList(), ct));
    }

    public Task<PagedResult<ShippableNoteRow>> Handle(ListShippableDeliveryNotes q, CancellationToken ct)
    {
        var src = db.DeliveryNotes.AsNoTracking().Where(d => d.Status == DeliveryStatus.Validated
            && !db.ShipmentDeliveryNotes.Any(sn => sn.DeliveryNoteId == d.Id && db.Shipments.Any(s => s.Id == sn.ShipmentId && !Inactive.Contains(s.Status))));
        if (q.CustomerId is { } c) src = src.Where(d => d.CustomerId == c);
        var rows = from d in src
                   join cu in db.Customers on d.CustomerId equals cu.Id
                   select new { d, cu.Name };
        if (q.Page.Like is { } like) rows = rows.Where(r => EF.Functions.ILike(r.d.Number, like) || EF.Functions.ILike(r.Name, like) || EF.Functions.ILike(r.d.SalesOrder!.Number, like));
        return rows.OrderByDescending(r => r.d.DeliveryDate).ThenByDescending(r => r.d.Number)
            .Select(r => new ShippableNoteRow(r.d.Id, r.d.Number, r.d.DeliveryDate, r.d.CustomerId, r.Name, r.d.SalesOrder!.Number, r.d.Lines.All(l => l.InvoicedQuantity >= l.Quantity)))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<IReadOnlyList<Option>> Handle(ListDrivers q, CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(u => u.IsActive && db.UserRoles.Any(ur => ur.UserId == u.Id && db.RolePermissions.Any(p => p.RoleId == ur.RoleId && p.Permission == Permissions.Deliveries.Drive)))
            .OrderBy(u => u.FullName).Select(u => new Option(u.Id, u.FullName, u.Email)).ToListAsync(ct);

    public async Task<DriverRoute> Handle(GetMyRoute q, CancellationToken ct)
    {
        var date = q.Date ?? Today;
        var me = user.UserId ?? throw new ForbiddenException("Sign in as a driver.");

        // The day's stops, plus anything still on the road from an earlier day.
        var stops = await (from x in db.Shipments.AsNoTracking()
                           where x.DriverId == me && x.Status != ShipmentStatus.Cancelled && x.Status != ShipmentStatus.ToPrepare
                                 && (x.ScheduledDate == date || (x.Status == ShipmentStatus.InTransit && x.ScheduledDate < date))
                           join cu in db.Customers on x.CustomerId equals cu.Id
                           orderby x.RouteOrder, x.TimeSlot, x.Number
                           select new DriverStop(x.Id, x.Number, x.RouteOrder, x.Status, x.TimeSlot, x.ScheduledDate, cu.Name, x.AddressLine1, x.AddressLine2, x.City,
                               x.ContactName, x.ContactPhone ?? cu.Phone, x.Parcels, x.CodAmount, x.CollectedAmount, x.CollectedMethod, x.Notes,
                               ""))
            .ToListAsync(ct);
        var numbers = await NoteNumbersAsync(stops.Select(r => r.Id).ToList(), ct);
        stops = stops.Select(r => r with { DeliveryNoteNumbers = numbers.GetValueOrDefault(r.Id) ?? "" }).ToList();
        return new DriverRoute(date, stops, stops.Sum(s => s.Parcels), stops.Sum(s => s.CodAmount), stops.Sum(s => s.CollectedAmount ?? 0));
    }

    // ---------- Commands ----------

    /// <summary>Validated delivery notes of one customer that no active shipment carries yet.</summary>
    private async Task<List<DeliveryNote>> ShippableAsync(IReadOnlyCollection<Guid> ids, Guid? exceptShipment, CancellationToken ct)
    {
        var notes = await db.DeliveryNotes.AsNoTracking().Where(d => ids.Contains(d.Id)).ToListAsync(ct);
        if (notes.Count != ids.Distinct().Count()) throw new NotFoundException("DeliveryNote", string.Join(",", ids));
        var notValidated = notes.FirstOrDefault(n => n.Status != DeliveryStatus.Validated);
        if (notValidated is not null)
        {
            throw new DomainException("DELIVERY_NOTE_NOT_SHIPPABLE", $"{notValidated.Number} is not a validated delivery note.", new Dictionary<string, object?> { ["number"] = notValidated.Number });
        }

        if (notes.Select(n => n.CustomerId).Distinct().Count() > 1) throw new DomainException("MIXED_CUSTOMERS", "All delivery notes must belong to the same customer.");
        var taken = await (from sn in db.ShipmentDeliveryNotes
                           join s in db.Shipments on sn.ShipmentId equals s.Id
                           join d in db.DeliveryNotes on sn.DeliveryNoteId equals d.Id
                           where ids.Contains(sn.DeliveryNoteId) && !Inactive.Contains(s.Status) && s.Id != exceptShipment
                           select new { d.Number, Shipment = s.Number }).FirstOrDefaultAsync(ct);
        if (taken is not null)
        {
            throw new DomainException("ALREADY_SHIPPED", $"{taken.Number} is already in shipment {taken.Shipment}.",
                new Dictionary<string, object?> { ["number"] = taken.Number, ["shipment"] = taken.Shipment });
        }

        return notes;
    }

    public async Task<ShipmentDto> Handle(CreateShipment c, CancellationToken ct)
    {
        var notes = await ShippableAsync(c.DeliveryNoteIds, null, ct);
        var now = DateTime.UtcNow;
        var shipment = Shipment.Create(await numbers.NextAsync(DocumentType.Shipment, Today, ct), notes[0].CustomerId, user.UserId, now);
        foreach (var note in notes) shipment.DeliveryNotes.Add(new ShipmentDeliveryNote { ShipmentId = shipment.Id, DeliveryNoteId = note.Id });
        await ApplyAsync(shipment, c.Shipment, ct);
        shipment.CodAmount = c.Shipment.CodAmount
            ?? await CodCalculator.SuggestedAsync(db, c.DeliveryNoteIds, c.Shipment.DeliveryFee, c.Shipment.FeeBillable, null, ct);
        db.Shipments.Add(shipment);
        audit.Record("ShipmentCreated", nameof(Shipment), shipment.Id, new { shipment.Number, DeliveryNotes = notes.Select(n => n.Number).ToList(), shipment.CodAmount });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetShipment(shipment.Id), ct);
    }

    public async Task<ShipmentDto> Handle(UpdateShipment c, CancellationToken ct)
    {
        var shipment = await LoadAsync(c.Id, false, ct);
        shipment.EnsureEditable();
        await ApplyAsync(shipment, c.Shipment, ct);
        if (c.Shipment.CodAmount is { } cod && cod != shipment.CodAmount)
        {
            audit.Record("ShipmentCodChanged", nameof(Shipment), shipment.Id, new { shipment.Number, From = shipment.CodAmount, To = cod });
            shipment.CodAmount = cod;
        }

        await db.SaveChangesAsync(ct);
        return await Handle(new GetShipment(shipment.Id), ct);
    }

    private async Task ApplyAsync(Shipment x, ShipmentInput input, CancellationToken ct)
    {
        if (input.DriverId is { } driverId && !await db.Users.AnyAsync(u => u.Id == driverId && u.IsActive, ct)) throw new NotFoundException("Driver", driverId);
        if (input.CarrierId is { } carrierId && !await db.Carriers.AnyAsync(k => k.Id == carrierId && k.IsActive, ct)) throw new NotFoundException("Carrier", carrierId);

        // A new driver or day puts the stop at the end of that route.
        if (x.DriverId != input.DriverId || x.ScheduledDate != input.ScheduledDate || x.RouteOrder == 0)
        {
            x.RouteOrder = 1 + (await db.Shipments.Where(s => s.Id != x.Id && s.DriverId == input.DriverId && s.ScheduledDate == input.ScheduledDate)
                .MaxAsync(s => (int?)s.RouteOrder, ct) ?? 0);
        }

        x.Mode = input.Mode;
        x.DriverId = input.DriverId;
        x.CarrierId = input.CarrierId;
        x.TrackingNumber = Clean(input.TrackingNumber);
        x.AddressLine1 = input.AddressLine1.Trim();
        x.AddressLine2 = Clean(input.AddressLine2);
        x.City = input.City.Trim();
        x.PostalCode = Clean(input.PostalCode);
        x.ContactName = Clean(input.ContactName);
        x.ContactPhone = Clean(input.ContactPhone);
        x.ScheduledDate = input.ScheduledDate;
        x.TimeSlot = input.TimeSlot;
        x.Parcels = input.Parcels;
        x.WeightKg = input.WeightKg;
        x.DeliveryFee = input.DeliveryFee;
        x.FeeBillable = input.FeeBillable && input.DeliveryFee > 0;
        x.Notes = Clean(input.Notes);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private async Task<Shipment> LoadAsync(Guid id, bool asDriver, CancellationToken ct)
    {
        var x = await db.Shipments.Include(s => s.DeliveryNotes).Include(s => s.History).FirstOrDefaultAsync(s => s.Id == id, ct) ?? throw new NotFoundException("Shipment", id);

        // A driver acts only on his own shipments; someone else's is reported as not found.
        if (asDriver && x.DriverId != user.UserId) throw new NotFoundException("Shipment", id);
        return x;
    }

    public async Task<ShipmentDto> Handle(ChangeShipmentStatus c, CancellationToken ct)
    {
        if (c.Target is ShipmentStatus.Delivered or ShipmentStatus.Returned)
        {
            throw new DomainException("USE_DEDICATED_ACTION", "Use the deliver or return action.");
        }

        if (c.AsDriver && c.Target is not (ShipmentStatus.InTransit or ShipmentStatus.Failed)) throw new ForbiddenException("A driver can only start or fail a delivery.");
        var x = await LoadAsync(c.Id, c.AsDriver, ct);
        var carrier = x.Mode == DeliveryMode.Carrier && x.CarrierId is { } cid ? await db.Carriers.IgnoreQueryFilters([QueryFilters.SoftDelete]).FirstAsync(k => k.Id == cid, ct) : null;
        var from = x.Status;
        x.MoveTo(c.Target, user.UserId, DateTime.UtcNow, c.Note);

        if (carrier is not null && c.Target == ShipmentStatus.InTransit)
        {
            // Handing the parcels to the carrier registers the shipment with its integration (manual: keeps the typed tracking number).
            var customer = await db.Customers.Where(k => k.Id == x.CustomerId).Select(k => k.Name).FirstAsync(ct);
            var result = await adapters.Get(carrier.AdapterKey).CreateShipmentAsync(carrier, new CarrierShipmentRequest(x.Id, x.Number, x.TrackingNumber, customer,
                string.Join(", ", new[] { x.AddressLine1, x.AddressLine2 }.Where(s => !string.IsNullOrWhiteSpace(s))), x.City, x.ContactPhone, x.Parcels, x.WeightKg, x.CodAmount), ct);
            x.TrackingNumber = result.TrackingNumber ?? x.TrackingNumber;
        }
        else if (carrier is not null && c.Target == ShipmentStatus.Cancelled && from == ShipmentStatus.Ready)
        {
            await adapters.Get(carrier.AdapterKey).CancelAsync(carrier, x.TrackingNumber, ct);
        }

        audit.Record("ShipmentStatusChanged", nameof(Shipment), x.Id, new { x.Number, From = from.ToString(), To = c.Target.ToString(), c.Note });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetShipment(x.Id, c.AsDriver), ct);
    }

    public async Task<ShipmentDto> Handle(DeliverShipment c, CancellationToken ct)
    {
        var x = await LoadAsync(c.Id, c.AsDriver, ct);
        var collected = c.CollectedAmount ?? 0;
        if (x.Mode == DeliveryMode.Driver)
        {
            // Our driver brings back a proof: who received the parcels, and a drawn signature or a photo.
            if (string.IsNullOrWhiteSpace(c.ReceiverName) || (c.SignatureFileId is null && c.PhotoFileId is null))
            {
                throw new DomainException("DELIVERY_PROOF_REQUIRED", "Receiver name and a signature or a photo are required.");
            }

            if (collected > 0 && c.CollectedMethod is not (PaymentMethod.Cash or PaymentMethod.Cheque)) throw new DomainException("COLLECT_METHOD", "Collected in cash or by cheque.");
        }

        foreach (var fileId in new[] { c.SignatureFileId, c.PhotoFileId }.Where(f => f != null))
        {
            if (!await db.StoredFiles.AnyAsync(f => f.Id == fileId, ct)) throw new NotFoundException("File", fileId!.Value);
        }

        x.MoveTo(ShipmentStatus.Delivered, user.UserId, DateTime.UtcNow, c.Note);
        x.ReceiverName = Clean(c.ReceiverName);
        x.SignatureFileId = c.SignatureFileId;
        x.PhotoFileId = c.PhotoFileId;
        x.CollectedAmount = collected > 0 ? Money.Round(collected) : null;
        x.CollectedMethod = collected > 0 ? x.Mode == DeliveryMode.Carrier ? PaymentMethod.CashOnDelivery : c.CollectedMethod : null;
        x.CollectedReference = collected > 0 ? Clean(c.CollectedReference) : null;
        audit.Record("ShipmentDelivered", nameof(Shipment), x.Id, new { x.Number, x.ReceiverName, x.CodAmount, x.CollectedAmount, Method = x.CollectedMethod?.ToString() });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetShipment(x.Id, c.AsDriver), ct);
    }

    public async Task<ShipmentDto> Handle(ReturnShipment c, CancellationToken ct)
    {
        var x = await LoadAsync(c.Id, false, ct);
        Transitions.EnsureIn(x.Status, ShipmentStatus.Failed);
        var noteIds = x.DeliveryNotes.Select(n => n.DeliveryNoteId).ToList();
        var notes = await db.DeliveryNotes.Include(d => d.Lines).Where(d => noteIds.Contains(d.Id) && d.Status == DeliveryStatus.Validated).ToListAsync(ct);
        var lineIds = notes.SelectMany(n => n.Lines).Select(l => l.Id).ToList();

        // A draft invoice still holding these lines would invoice goods that came back: it must be removed first.
        var draft = await (from il in db.InvoiceLines
                           join i in db.Invoices on il.InvoiceId equals i.Id
                           where il.DeliveryNoteLineId != null && lineIds.Contains(il.DeliveryNoteLineId.Value) && i.Status == InvoiceStatus.Draft
                           select i.Number).FirstOrDefaultAsync(ct);
        if (draft is not null) throw new DomainException("DRAFT_INVOICE_EXISTS", $"Delete the draft invoice {draft} first.", new Dictionary<string, object?> { ["number"] = draft });

        var reason = Clean(c.Note) ?? x.FailureReason ?? "";
        var customer = await db.Customers.Where(k => k.Id == x.CustomerId).Select(k => k.Name).FirstAsync(ct);
        if (lineIds.Count > 0)
        {
            // Same lots, serials and locations as the exit: the stock journal shows the goods coming back from this shipment.
            await stock.PostAsync(new StockPosting(MovementType.CustomerReturn, nameof(Shipment), x.Id, x.Number,
                notes.SelectMany(n => n.Lines).Where(l => l.Quantity > 0)
                    .Select(l => new StockLine(l.VariantId, l.Quantity, null, l.LocationId, l.LotId, Serials: l.Serials, SourceLineId: l.Id)).ToList(),
                x.CustomerId, customer, reason), ct);
            await db.SaveChangesAsync(ct);
        }

        // Not invoiced: the order line is open again and its stock reserved again for a new delivery.
        var orderIds = notes.Select(n => n.SalesOrderId).Distinct().ToList();
        var orders = await db.SalesOrders.Include(o => o.Lines).Where(o => orderIds.Contains(o.Id)).ToListAsync(ct);
        foreach (var line in notes.SelectMany(n => n.Lines))
        {
            var uninvoiced = line.Quantity - line.InvoicedQuantity;
            if (uninvoiced <= 0) continue;
            var order = orders.First(o => o.Id == notes.First(n => n.Id == line.DeliveryNoteId).SalesOrderId);
            var ol = order.Lines.First(l => l.Id == line.SalesOrderLineId);
            ol.DeliveredQuantity = Math.Max(0, ol.DeliveredQuantity - uninvoiced);
            if (order.Status is not (SalesOrderStatus.Closed or SalesOrderStatus.Cancelled))
            {
                ol.ReservedQuantity += await stock.ReserveAsync(ol.Id, ol.VariantId, order.WarehouseId, uninvoiced, ct);
            }
        }

        foreach (var order in orders) order.RefreshStatus();
        foreach (var note in notes) note.Status = DeliveryStatus.Returned;

        // Invoiced part: a draft credit note per invoice, without restocking (the goods are already back); it is issued per DEC-01 rules.
        var invoiced = await (from il in db.InvoiceLines
                              join i in db.Invoices on il.InvoiceId equals i.Id
                              where il.DeliveryNoteLineId != null && lineIds.Contains(il.DeliveryNoteLineId.Value)
                                    && i.Status != InvoiceStatus.Draft && i.Status != InvoiceStatus.Cancelled && il.Quantity > il.CreditedQuantity
                              select new { il.Id, il.InvoiceId, Quantity = il.Quantity - il.CreditedQuantity }).ToListAsync(ct);
        var creditNotes = new List<string>();
        foreach (var group in invoiced.GroupBy(l => l.InvoiceId))
        {
            var dto = await invoicing.Handle(new CreateCreditNote(group.Key, $"Retour {x.Number}" + (reason.Length > 0 ? " — " + reason : ""), false,
                group.Select(l => new CreditLineInput(l.Id, l.Quantity)).ToList()), ct);
            creditNotes.Add(dto.Number);
        }

        x.MoveTo(ShipmentStatus.Returned, user.UserId, DateTime.UtcNow,
            creditNotes.Count == 0 ? Clean(c.Note) : string.Join(" — ", new[] { Clean(c.Note), string.Join(", ", creditNotes) }.Where(s => s is not null)));
        audit.Record("ShipmentReturned", nameof(Shipment), x.Id, new { x.Number, DeliveryNotes = notes.Select(n => n.Number).ToList(), CreditNotes = creditNotes, Reason = reason });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetShipment(x.Id), ct);
    }

    public async Task<ShipmentDto> Handle(InvoiceShipmentFee c, CancellationToken ct)
    {
        var x = await LoadAsync(c.Id, false, ct);
        if (!x.FeeBillable || x.DeliveryFee <= 0) throw new DomainException("FEE_NOT_BILLABLE", "This shipment has no billable delivery fee.");
        if (x.Status == ShipmentStatus.Cancelled) throw new DomainException("SHIPMENT_CANCELLED", "This shipment is cancelled.");
        if (await DeliveryFees.InvoicedAsync(db, x.Id, ct)) throw new DomainException("FEE_ALREADY_INVOICED", "The delivery fee is already on an invoice.");
        var invoice = new Invoice { Number = InvoicingHandlers.DraftNumber(), CustomerId = x.CustomerId, DocumentDate = Today };
        await DeliveryFees.AddLineAsync(db, invoice, x, 0, ct);
        invoice.Recalculate();
        db.Invoices.Add(invoice);
        audit.Record("ShipmentFeeInvoiced", nameof(Shipment), x.Id, new { x.Number, x.DeliveryFee, Invoice = invoice.Number });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetShipment(x.Id), ct);
    }

    public async Task<Unit> Handle(ReorderRoute c, CancellationToken ct)
    {
        var shipments = await db.Shipments.Where(s => c.ShipmentIds.Contains(s.Id)).ToListAsync(ct);
        if (shipments.Count != c.ShipmentIds.Distinct().Count()) throw new NotFoundException("Shipment", string.Join(",", c.ShipmentIds));
        var order = 1;
        foreach (var id in c.ShipmentIds) shipments.First(s => s.Id == id).RouteOrder = order++;
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }

    public async Task<ShipmentDto> Handle(RefreshShipmentTracking c, CancellationToken ct)
    {
        var x = await LoadAsync(c.Id, false, ct);
        if (x.Mode != DeliveryMode.Carrier || x.CarrierId is not { } cid) throw new DomainException("CARRIER_REQUIRED", "Only a carrier shipment has tracking.");
        var carrier = await db.Carriers.IgnoreQueryFilters([QueryFilters.SoftDelete]).FirstAsync(k => k.Id == cid, ct);
        var tracking = await adapters.Get(carrier.AdapterKey).GetTrackingAsync(carrier, x.TrackingNumber, ct);
        x.TrackingNumber = tracking.TrackingNumber ?? x.TrackingNumber;

        // Only statuses reachable by the flow are applied; delivery and failure from a carrier API arrive with Phase 2 adapters.
        if (tracking.Status is { } status && status is not (ShipmentStatus.Delivered or ShipmentStatus.Returned) && x.CanMoveTo(status))
        {
            x.MoveTo(status, user.UserId, DateTime.UtcNow, tracking.RawStatus ?? (status == ShipmentStatus.Failed ? carrier.Name : null));
        }

        await db.SaveChangesAsync(ct);
        return await Handle(new GetShipment(x.Id), ct);
    }
}

/// <summary>Default amount to collect (MONEY-01).</summary>
internal static class CodCalculator
{
    /// <summary>
    /// Open balance of the issued invoices behind the delivery notes, plus the not-yet-invoiced delivered quantities
    /// at their order price TTC (qty × order line TTC ÷ ordered qty), plus the billable fee TTC when it is not on an
    /// issued invoice yet; rounded to 2 decimals, plus the stamp duty when it is charged to the customer.
    /// An invoice also covering other delivery notes counts in full.
    /// </summary>
    public static async Task<decimal> SuggestedAsync(IAppDbContext db, IReadOnlyCollection<Guid> deliveryNoteIds, decimal fee, bool billable, Guid? shipmentId, CancellationToken ct)
    {
        var lines = await (from l in db.DeliveryNoteLines.AsNoTracking()
                           where deliveryNoteIds.Contains(l.DeliveryNoteId)
                           join o in db.SalesOrderLines on l.SalesOrderLineId equals o.Id
                           select new { l.Id, l.Quantity, l.InvoicedQuantity, Ordered = o.Quantity, o.TotalTtc }).ToListAsync(ct);
        var uninvoiced = lines.Sum(l => l.Ordered == 0 ? 0 : Math.Max(0, l.Quantity - l.InvoicedQuantity) * l.TotalTtc / l.Ordered);
        var lineIds = lines.Select(l => l.Id).ToList();
        var balance = await db.Invoices.AsNoTracking()
            .Where(i => (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid)
                        && i.Lines.Any(il => (il.DeliveryNoteLineId != null && lineIds.Contains(il.DeliveryNoteLineId.Value)) || (shipmentId != null && il.ShipmentId == shipmentId)))
            .SumAsync(i => (decimal?)(i.TotalTtc - i.PaidAmount - i.CreditedAmount), ct) ?? 0;
        var feeTtc = 0m;
        if (billable && fee > 0 && !(shipmentId is { } sid && await DeliveryFees.InvoicedAsync(db, sid, ct, issuedOnly: true)))
        {
            var rate = await DeliveryFees.TaxRateAsync(db, ct);
            feeTtc = Money.ComputeLine(1, fee, 0, rate).TotalTtc;
        }

        // Couriers collect in cash: the stamp duty charged to the customer (D71) is part of what they must bring back.
        // A cheque carries no duty, so the driver then collects less than this amount.
        var settings = await AccountingSettingsLoader.LoadAsync(db, ct);
        return settings.CashToCollect(Money.Round(uninvoiced + balance + feeTtc));
    }
}

/// <summary>Billable delivery fees as invoice service lines (D64).</summary>
internal static class DeliveryFees
{
    public static Task<bool> InvoicedAsync(IAppDbContext db, Guid shipmentId, CancellationToken ct, bool issuedOnly = false) =>
        db.InvoiceLines.AnyAsync(l => l.ShipmentId == shipmentId && db.Invoices.Any(i => i.Id == l.InvoiceId && i.Status != InvoiceStatus.Cancelled
            && (!issuedOnly || i.Status != InvoiceStatus.Draft)), ct);

    public static async Task<decimal> TaxRateAsync(IAppDbContext db, CancellationToken ct)
    {
        var variantId = await db.DeliverySettings.Select(s => s.FeeVariantId).FirstOrDefaultAsync(ct);
        if (variantId is not { } vid) return 0;
        return (await LineFiller.VariantsAsync(db, [vid], ct)).GetValueOrDefault(vid).TaxRate;
    }

    /// <summary>Adds the fee line of <paramref name="shipment"/> to a draft invoice; the caller recalculates and saves.</summary>
    public static async Task AddLineAsync(IAppDbContext db, Invoice invoice, Shipment shipment, int position, CancellationToken ct)
    {
        var variantId = await db.DeliverySettings.Select(s => s.FeeVariantId).FirstOrDefaultAsync(ct)
            ?? throw new DomainException("DELIVERY_FEE_PRODUCT_MISSING", "Choose the delivery fee item in the delivery settings.");
        var variant = (await LineFiller.VariantsAsync(db, [variantId], ct))[variantId];
        invoice.Lines.Add(new InvoiceLine
        {
            VariantId = variantId, ShipmentId = shipment.Id, Description = $"{variant.Name} — {shipment.Number}", Quantity = 1, UnitPriceHt = shipment.DeliveryFee,
            TaxRate = variant.TaxRate, Position = position,
        });
    }

    /// <summary>
    /// Invoice drafted from delivery notes: the billable fees of their shipments not invoiced yet go on it. Without a
    /// configured fee item the fee is skipped (never blocks invoicing) and stays visible as « à facturer » on the shipment.
    /// </summary>
    public static async Task AddForDeliveriesAsync(IAppDbContext db, Invoice invoice, IReadOnlyCollection<Guid> deliveryNoteIds, CancellationToken ct)
    {
        if (await db.DeliverySettings.Select(s => s.FeeVariantId).FirstOrDefaultAsync(ct) is null) return;
        var shipments = await db.Shipments
            .Where(s => s.FeeBillable && s.DeliveryFee > 0 && s.Status != ShipmentStatus.Cancelled && s.DeliveryNotes.Any(n => deliveryNoteIds.Contains(n.DeliveryNoteId))
                        && !db.InvoiceLines.Any(l => l.ShipmentId == s.Id && db.Invoices.Any(i => i.Id == l.InvoiceId && i.Status != InvoiceStatus.Cancelled)))
            .OrderBy(s => s.Number).ToListAsync(ct);
        var position = invoice.Lines.Count;
        foreach (var shipment in shipments) await AddLineAsync(db, invoice, shipment, position++, ct);
    }
}
