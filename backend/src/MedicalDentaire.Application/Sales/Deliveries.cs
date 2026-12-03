using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Purchasing;
using MedicalDentaire.Application.Stock;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Sales;

public sealed record DeliveryLineDto(Guid Id, Guid SalesOrderLineId, Guid VariantId, string Sku, string Name, decimal Ordered, decimal Quantity, decimal PickedQuantity,
    Guid LocationId, string LocationCode, Guid? LotId, string? LotNumber, DateOnly? ExpiryDate, IReadOnlyList<string> Serials, bool TrackSerials);

public sealed record DeliveryDto(Guid Id, string Number, Guid SalesOrderId, string OrderNumber, Guid CustomerId, string CustomerName, Guid WarehouseId,
    DateOnly DeliveryDate, DeliveryStatus Status, string? Notes, IReadOnlyList<DeliveryLineDto> Lines);

public sealed record DeliveryLineInput(Guid? Id, Guid SalesOrderLineId, decimal Quantity, Guid LocationId, Guid? LotId, IReadOnlyList<string> Serials);

public sealed record ListDeliveries(PageRequest Page, DeliveryStatus? Status, Guid? CustomerId) : IQuery<PagedResult<DocumentRow>>;
public sealed record GetDelivery(Guid Id) : IQuery<DeliveryDto>;

/// <summary>Draft delivery for what remains to deliver on an order, with lots proposed FEFO from the reserved stock.</summary>
public sealed record CreateDelivery(Guid SalesOrderId) : ICommand<DeliveryDto>;
public sealed record SaveDelivery(Guid Id, DateOnly DeliveryDate, string? Notes, IReadOnlyList<DeliveryLineInput> Lines) : ICommand<DeliveryDto>;

/// <summary>Picking check: a scan confirms one unit of a line (matching lot when the code carries one).</summary>
public sealed record PickDelivery(Guid Id, Guid VariantId, string? LotNumber, string? Serial) : ICommand<DeliveryDto>;
public sealed record ValidateDelivery(Guid Id, MovementType Type = MovementType.Delivery, string? CreditOverrideReason = null) : ICommand<DeliveryDto>;
public sealed record CancelDelivery(Guid Id) : ICommand<DeliveryDto>;

internal sealed class SaveDeliveryValidator : AbstractValidator<SaveDelivery>
{
    public SaveDeliveryValidator()
    {
        RuleFor(x => x.Notes).MaximumLength(ValidationRules.DocumentNotes);
        RuleForEach(x => x.Lines).ChildRules(l =>
        {
            l.RuleFor(x => x.SalesOrderLineId).NotEmpty();
            l.RuleFor(x => x.LocationId).NotEmpty();
            l.RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0);
            l.RuleForEach(x => x.Serials).MaximumLength(64);
        });
    }
}

internal sealed class PickDeliveryValidator : AbstractValidator<PickDelivery>
{
    public PickDeliveryValidator()
    {
        RuleFor(x => x.VariantId).NotEmpty();
        RuleFor(x => x.LotNumber).MaximumLength(64);
        RuleFor(x => x.Serial).MaximumLength(64);
    }
}

internal sealed class DeliveryHandlers(IAppDbContext db, INumberSequence numbers, IStockEngine stock, IAuditTrail audit, ICustomerCredit credit)
    : IQueryHandler<ListDeliveries, PagedResult<DocumentRow>>, IQueryHandler<GetDelivery, DeliveryDto>, ICommandHandler<CreateDelivery, DeliveryDto>,
        ICommandHandler<SaveDelivery, DeliveryDto>, ICommandHandler<PickDelivery, DeliveryDto>, ICommandHandler<ValidateDelivery, DeliveryDto>, ICommandHandler<CancelDelivery, DeliveryDto>
{
    public Task<PagedResult<DocumentRow>> Handle(ListDeliveries q, CancellationToken ct)
    {
        var src = db.DeliveryNotes.AsNoTracking();
        if (q.Status is { } s) src = src.Where(x => x.Status == s);
        if (q.CustomerId is { } c) src = src.Where(x => x.CustomerId == c);
        if (q.Page.Like is { } like) src = src.Where(x => EF.Functions.ILike(x.Number, like) || EF.Functions.ILike(x.SalesOrder!.Number, like));
        return (from d in src
                join cu in db.Customers on d.CustomerId equals cu.Id
                orderby d.DeliveryDate descending, d.Number descending
                select new DocumentRow(d.Id, d.Number, d.DeliveryDate, d.CustomerId, cu.Name, 0, d.Status.ToString(),
                    d.Lines.Sum(l => l.Quantity) == 0 ? 0 : d.Lines.Sum(l => l.PickedQuantity) / d.Lines.Sum(l => l.Quantity), d.SalesOrder!.Number, 0)).ToPageAsync(q.Page, ct);
    }

    public async Task<DeliveryDto> Handle(GetDelivery q, CancellationToken ct)
    {
        var d = await db.DeliveryNotes.AsNoTracking().Include(x => x.Lines).Include(x => x.SalesOrder!).ThenInclude(o => o.Lines).FirstOrDefaultAsync(x => x.Id == q.Id, ct)
            ?? throw new NotFoundException("DeliveryNote", q.Id);
        var customer = await db.Customers.Where(c => c.Id == d.CustomerId).Select(c => c.Name).FirstAsync(ct);
        var variantIds = d.Lines.Select(l => l.VariantId).ToList();
        var variants = await db.Variants.AsNoTracking().Where(v => variantIds.Contains(v.Id))
            .Select(v => new { v.Id, v.Sku, Name = v.Name == null ? v.Product!.Name : v.Product!.Name + " — " + v.Name, v.Product.TrackSerials }).ToDictionaryAsync(v => v.Id, ct);
        var locIds = d.Lines.Select(l => l.LocationId).ToList();
        var locations = await db.Locations.AsNoTracking().Where(l => locIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, l => l.Code, ct);
        var lotIds = d.Lines.Where(l => l.LotId != null).Select(l => l.LotId!.Value).ToList();
        var lots = await db.Lots.AsNoTracking().Where(l => lotIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, ct);
        return new DeliveryDto(d.Id, d.Number, d.SalesOrderId, d.SalesOrder!.Number, d.CustomerId, customer, d.WarehouseId, d.DeliveryDate, d.Status, d.Notes,
            d.Lines.Select(l =>
            {
                var v = variants[l.VariantId];
                var lot = l.LotId is { } lid ? lots.GetValueOrDefault(lid) : null;
                return new DeliveryLineDto(l.Id, l.SalesOrderLineId, l.VariantId, v.Sku, v.Name, d.SalesOrder.Lines.First(o => o.Id == l.SalesOrderLineId).Quantity,
                    l.Quantity, l.PickedQuantity, l.LocationId, locations.GetValueOrDefault(l.LocationId) ?? "", l.LotId, lot?.LotNumber, lot?.ExpiryDate, l.Serials, v.TrackSerials);
            }).OrderBy(l => l.Name).ThenBy(l => l.ExpiryDate ?? DateOnly.MaxValue).ToList()); // same product: FEFO order, as picked
    }

    public async Task<DeliveryDto> Handle(CreateDelivery c, CancellationToken ct)
    {
        var order = await db.SalesOrders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == c.SalesOrderId, ct) ?? throw new NotFoundException("SalesOrder", c.SalesOrderId);
        var delivery = await DraftForOrderAsync(order, ct);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetDelivery(delivery.Id), ct);
    }

    /// <summary>Proposes a draft delivery of what remains to deliver, FEFO over the stock available to the order; the caller saves.</summary>
    internal async Task<DeliveryNote> DraftForOrderAsync(SalesOrder order, CancellationToken ct)
    {
        if (order.Status is not (SalesOrderStatus.Confirmed or SalesOrderStatus.PartiallyDelivered)) throw new DomainException("ORDER_NOT_DELIVERABLE", "Only a confirmed order can be delivered.");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var delivery = new DeliveryNote
        {
            Number = await numbers.NextAsync(DocumentType.DeliveryNote, today, ct), SalesOrderId = order.Id, CustomerId = order.CustomerId,
            WarehouseId = order.WarehouseId, DeliveryDate = today,
        };

        foreach (var line in order.Lines.Where(l => l.Quantity > l.DeliveredQuantity).OrderBy(l => l.Position))
        {
            var remaining = line.Quantity - line.DeliveredQuantity;
            // FEFO over what this order may take (its own reservations + free stock): the earliest expiry must leave first even
            // when a later lot holds the bigger reservation; validation moves the reservations to the lots actually delivered.
            // Lots without expiry come last, then the oldest receipt first (FIFO).
            var sources = await (from l in db.StockLevels
                                 join loc in db.Locations on l.LocationId equals loc.Id
                                 join lot in db.Lots on l.LotId equals lot.Id into lots
                                 from lot in lots.DefaultIfEmpty()
                                 let reservedForMe = db.StockReservations.Where(r => r.StockLevelId == l.Id && r.SalesOrderLineId == line.Id && r.Status == ReservationStatus.Active).Sum(r => (decimal?)r.Quantity) ?? 0
                                 where l.VariantId == line.VariantId && loc.WarehouseId == order.WarehouseId && loc.Kind != LocationKind.Quarantine && l.OnHand > 0
                                       && (lot == null || (lot.Status == LotStatus.Active && (lot.ExpiryDate == null || lot.ExpiryDate >= today)))
                                 orderby lot == null ? DateOnly.MaxValue : lot.ExpiryDate ?? DateOnly.MaxValue, lot == null ? DateTime.MaxValue : lot.CreatedAt
                                 select new { l.LocationId, l.LotId, Free = l.OnHand - l.Reserved + reservedForMe }).ToListAsync(ct);
            foreach (var source in sources)
            {
                if (remaining <= 0) break;
                var take = Math.Min(source.Free, remaining);
                if (take <= 0) continue;
                delivery.Lines.Add(new DeliveryNoteLine { SalesOrderLineId = line.Id, VariantId = line.VariantId, Quantity = take, LocationId = source.LocationId, LotId = source.LotId });
                remaining -= take;
            }
        }

        if (delivery.Lines.Count == 0) throw new DomainException("NO_STOCK_TO_DELIVER", "No sellable stock for this order.");
        db.DeliveryNotes.Add(delivery);
        return delivery;
    }

    private async Task<DeliveryNote> DraftAsync(Guid id, CancellationToken ct)
    {
        var d = await db.DeliveryNotes.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("DeliveryNote", id);
        if (d.Status != DeliveryStatus.Draft) throw new DomainException("DOCUMENT_LOCKED", "This delivery note is already validated.");
        return d;
    }

    public async Task<DeliveryDto> Handle(SaveDelivery c, CancellationToken ct)
    {
        var d = await DraftAsync(c.Id, ct);
        d.DeliveryDate = c.DeliveryDate;
        d.Notes = c.Notes;
        var orderLines = await db.SalesOrderLines.Where(l => l.SalesOrderId == d.SalesOrderId).ToDictionaryAsync(l => l.Id, ct);
        var keep = c.Lines.Where(l => l.Id != null).Select(l => l.Id!.Value).ToHashSet();
        d.Lines.RemoveAll(l => !keep.Contains(l.Id));
        foreach (var input in c.Lines.Where(l => l.Quantity > 0))
        {
            if (!orderLines.TryGetValue(input.SalesOrderLineId, out var orderLine)) throw new NotFoundException("SalesOrderLine", input.SalesOrderLineId);
            var line = input.Id is { } lid ? d.Lines.First(l => l.Id == lid) : Add(d.Lines, new DeliveryNoteLine { SalesOrderLineId = orderLine.Id, VariantId = orderLine.VariantId });
            line.Quantity = input.Quantity;
            line.LocationId = input.LocationId;
            line.LotId = input.LotId;
            line.Serials = input.Serials.ToList();
        }

        foreach (var group in d.Lines.GroupBy(l => l.SalesOrderLineId))
        {
            var ol = orderLines[group.Key];
            if (group.Sum(l => l.Quantity) > ol.Quantity - ol.DeliveredQuantity) throw new DomainException("DELIVERY_TOO_LARGE", "Cannot deliver more than ordered.");
        }

        await db.SaveChangesAsync(ct);
        return await Handle(new GetDelivery(d.Id), ct);
    }

    public async Task<DeliveryDto> Handle(PickDelivery c, CancellationToken ct)
    {
        var d = await DraftAsync(c.Id, ct);
        var lotId = c.LotNumber is null ? null : await db.Lots.Where(l => l.VariantId == c.VariantId && l.LotNumber == c.LotNumber).Select(l => (Guid?)l.Id).FirstOrDefaultAsync(ct);
        var open = d.Lines.Where(l => l.VariantId == c.VariantId && l.PickedQuantity < l.Quantity).ToList();
        if (open.Count == 0) throw new DomainException("NOT_IN_DELIVERY", "This product is not expected (or already fully picked) on this delivery.");
        var openLots = open.Where(l => l.LotId != null).Select(l => l.LotId!.Value).ToList();
        var expiries = await db.Lots.Where(l => openLots.Contains(l.Id)).ToDictionaryAsync(l => l.Id, l => l.ExpiryDate ?? DateOnly.MaxValue, ct);
        var line = open.FirstOrDefault(l => lotId != null && l.LotId == lotId)
            // Another lot than proposed: take the unit off the latest-expiry line so the rest of the proposal stays FEFO.
            ?? open.OrderByDescending(l => l.LotId is { } id ? expiries.GetValueOrDefault(id, DateOnly.MaxValue) : DateOnly.MaxValue).First();
        if (lotId is not null && line.LotId != lotId)
        {
            // The picker took another lot: move this one unit to a line of the lot in hand instead of relabelling the
            // whole proposed line, whose other units are still of the proposed lot.
            var target = d.Lines.FirstOrDefault(l => l.SalesOrderLineId == line.SalesOrderLineId && l.LotId == lotId);
            if (target is null)
            {
                var warehouseId = d.WarehouseId;
                var locationId = await (from l in db.StockLevels
                                        join loc in db.Locations on l.LocationId equals loc.Id
                                        where l.VariantId == c.VariantId && l.LotId == lotId && l.OnHand > 0 && loc.WarehouseId == warehouseId && loc.Kind != LocationKind.Quarantine
                                        orderby l.LocationId == line.LocationId descending
                                        select (Guid?)l.LocationId).FirstOrDefaultAsync(ct) ?? line.LocationId;
                target = Add(d.Lines, new DeliveryNoteLine { SalesOrderLineId = line.SalesOrderLineId, VariantId = line.VariantId, LocationId = locationId, LotId = lotId });
            }

            line.Quantity -= 1;
            target.Quantity += 1;
            if (line.Quantity == 0) d.Lines.Remove(line);
            line = target;
        }

        if (!string.IsNullOrWhiteSpace(c.Serial) && !line.Serials.Contains(c.Serial)) line.Serials = [.. line.Serials, c.Serial.Trim()];
        line.PickedQuantity += 1;
        await db.SaveChangesAsync(ct);
        return await Handle(new GetDelivery(d.Id), ct);
    }

    public async Task<DeliveryDto> Handle(ValidateDelivery c, CancellationToken ct)
    {
        var d = await DraftAsync(c.Id, ct);
        var order = await db.SalesOrders.Include(o => o.Lines).FirstAsync(o => o.Id == d.SalesOrderId, ct);
        var customer = await db.Customers.Where(x => x.Id == d.CustomerId).Select(x => x.Name).FirstAsync(ct);

        // Q3: the delivered value is already in the outstanding through its order line, so nothing is added; the delivery is
        // refused only if the customer is already beyond the limit, unless its order was confirmed with an override.
        if (order.CreditOverrideReason is null)
        {
            await credit.EnsureWithinLimitAsync(d.CustomerId, 0, c.CreditOverrideReason, nameof(DeliveryNote), d.Id, d.Number, ct);
        }

        await ValidateAsync(d, order, customer, c.Type, consumeReservations: true, ct);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetDelivery(d.Id), ct);
    }

    /// <summary>Posts the stock exit of a draft delivery and updates its order; the caller saves.</summary>
    internal async Task ValidateAsync(DeliveryNote d, SalesOrder order, string customerName, MovementType type, bool consumeReservations, CancellationToken ct)
    {
        if (d.Lines.Count == 0) throw new DomainException("EMPTY_DOCUMENT", "Add at least one line.");
        await stock.PostAsync(new StockPosting(type, nameof(DeliveryNote), d.Id, d.Number,
            d.Lines.Select(l => new StockLine(l.VariantId, l.Quantity, l.LocationId, null, l.LotId, Serials: l.Serials, SourceLineId: l.Id,
                ReservationLineId: consumeReservations ? l.SalesOrderLineId : null)).ToList(),
            d.CustomerId, customerName), ct);
        foreach (var group in d.Lines.GroupBy(l => l.SalesOrderLineId))
        {
            var ol = order.Lines.First(l => l.Id == group.Key);
            ol.DeliveredQuantity += group.Sum(l => l.Quantity);
            ol.ReservedQuantity = Math.Max(0, ol.ReservedQuantity - group.Sum(l => l.Quantity));
        }

        order.RefreshStatus();
        d.Status = DeliveryStatus.Validated;
        d.ValidatedAt = DateTime.UtcNow;
        audit.Record("DeliveryValidated", nameof(DeliveryNote), d.Id, new { d.Number, Order = order.Number });
    }

    public async Task<DeliveryDto> Handle(CancelDelivery c, CancellationToken ct)
    {
        var d = await DraftAsync(c.Id, ct);
        d.Status = DeliveryStatus.Cancelled;
        await db.SaveChangesAsync(ct);
        return await Handle(new GetDelivery(d.Id), ct);
    }

    private static T Add<T>(List<T> list, T item)
    {
        list.Add(item);
        return item;
    }
}
