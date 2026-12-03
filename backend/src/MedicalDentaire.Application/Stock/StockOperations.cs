using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Stock;

// ---------- Adjustments ----------

public sealed record AdjustmentLineDto(Guid? Id, Guid VariantId, string? Sku, string? Name, Guid LocationId, string? LocationCode,
    string? LotNumber, DateOnly? ExpiryDate, decimal Quantity, IReadOnlyList<string> Serials);

public sealed record AdjustmentDto(Guid? Id, string? Number, Guid WarehouseId, string? WarehouseName, DateOnly Date, string Reason,
    OperationStatus Status, IReadOnlyList<AdjustmentLineDto> Lines);

public sealed record OperationRow(Guid Id, string Number, DateOnly Date, string Warehouse, string? Target, string? Reason, OperationStatus Status, int LineCount);

public sealed record ListAdjustments(PageRequest Page) : IQuery<PagedResult<OperationRow>>;

public sealed record GetAdjustment(Guid Id) : IQuery<AdjustmentDto>;

public sealed record SaveAdjustment(AdjustmentDto Adjustment) : ICommand<AdjustmentDto>;

public sealed record ValidateAdjustment(Guid Id) : ICommand<AdjustmentDto>;

internal sealed class SaveAdjustmentValidator : AbstractValidator<SaveAdjustment>
{
    public SaveAdjustmentValidator()
    {
        RuleFor(x => x.Adjustment.WarehouseId).NotEmpty();
        RuleFor(x => x.Adjustment.Reason).NotEmpty().MaximumLength(300);
        RuleForEach(x => x.Adjustment.Lines).ChildRules(l =>
        {
            l.RuleFor(x => x.VariantId).NotEmpty();
            l.RuleFor(x => x.LocationId).NotEmpty();
            l.RuleFor(x => x.Quantity).NotEqual(0);
            l.RuleFor(x => x.LotNumber).MaximumLength(64);
            l.RuleForEach(x => x.Serials).MaximumLength(64);
        });
    }
}

internal sealed class SaveTransferValidator : AbstractValidator<SaveTransfer>
{
    public SaveTransferValidator()
    {
        RuleFor(x => x.Transfer.FromWarehouseId).NotEmpty();
        RuleFor(x => x.Transfer.ToWarehouseId).NotEmpty();
        RuleFor(x => x.Transfer.Notes).MaximumLength(ValidationRules.Text);
        RuleForEach(x => x.Transfer.Lines).ChildRules(l =>
        {
            l.RuleFor(x => x.VariantId).NotEmpty();
            l.RuleFor(x => x.FromLocationId).NotEmpty();
            l.RuleFor(x => x.ToLocationId).NotEmpty();
            l.RuleFor(x => x.Quantity).GreaterThan(0);
            l.RuleForEach(x => x.Serials).MaximumLength(64);
        });
    }
}

internal sealed class OpenCountValidator : AbstractValidator<OpenCount>
{
    public OpenCountValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Scope).IsInEnum();
        RuleFor(x => x.Notes).MaximumLength(ValidationRules.Text);
    }
}

internal sealed class RecordCountValidator : AbstractValidator<RecordCount>
{
    public RecordCountValidator()
    {
        RuleFor(x => x.VariantId).NotEmpty();
        RuleFor(x => x.LocationId).NotEmpty();
        RuleFor(x => x.LotNumber).MaximumLength(64);
        RuleFor(x => x.Quantity).GreaterThanOrEqualTo(0);
    }
}

internal sealed class SetLotStatusValidator : AbstractValidator<SetLotStatus>
{
    public SetLotStatusValidator() => RuleFor(x => x.Status).IsInEnum();
}

internal sealed class AdjustmentHandlers(IAppDbContext db, INumberSequence numbers, IStockEngine stock, IAuditTrail audit, ICurrentUser user)
    : IQueryHandler<ListAdjustments, PagedResult<OperationRow>>, IQueryHandler<GetAdjustment, AdjustmentDto>,
        ICommandHandler<SaveAdjustment, AdjustmentDto>, ICommandHandler<ValidateAdjustment, AdjustmentDto>
{
    public Task<PagedResult<OperationRow>> Handle(ListAdjustments q, CancellationToken ct)
    {
        var src = db.StockAdjustments.AsNoTracking();
        if (q.Page.Like is { } like) src = src.Where(a => EF.Functions.ILike(a.Number, like) || EF.Functions.ILike(a.Reason, like));
        return src.OrderByDescending(a => a.CreatedAt)
            .Select(a => new OperationRow(a.Id, a.Number, a.Date, a.Warehouse!.Name, null, a.Reason, a.Status, a.Lines.Count)).ToPageAsync(q.Page, ct);
    }

    public async Task<AdjustmentDto> Handle(GetAdjustment q, CancellationToken ct)
    {
        var a = await db.StockAdjustments.AsNoTracking().Include(x => x.Lines).Include(x => x.Warehouse).FirstOrDefaultAsync(x => x.Id == q.Id, ct)
            ?? throw new NotFoundException("StockAdjustment", q.Id);
        var ids = a.Lines.Select(l => l.VariantId).ToList();
        var variants = await db.Variants.AsNoTracking().Where(v => ids.Contains(v.Id)).Select(v => new { v.Id, v.Sku, Name = v.Name == null ? v.Product!.Name : v.Product!.Name + " — " + v.Name }).ToDictionaryAsync(v => v.Id, ct);
        var locIds = a.Lines.Select(l => l.LocationId).ToList();
        var locations = await db.Locations.AsNoTracking().Where(l => locIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, l => l.Code, ct);
        return new AdjustmentDto(a.Id, a.Number, a.WarehouseId, a.Warehouse?.Name, a.Date, a.Reason, a.Status,
            a.Lines.Select(l => new AdjustmentLineDto(l.Id, l.VariantId, variants.GetValueOrDefault(l.VariantId)?.Sku, variants.GetValueOrDefault(l.VariantId)?.Name,
                l.LocationId, locations.GetValueOrDefault(l.LocationId), l.LotNumber, l.ExpiryDate, l.Quantity, l.Serials)).ToList());
    }

    public async Task<AdjustmentDto> Handle(SaveAdjustment c, CancellationToken ct)
    {
        var input = c.Adjustment;
        var a = input.Id is { } id
            ? await db.StockAdjustments.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("StockAdjustment", id)
            : db.StockAdjustments.Add(new StockAdjustment { Number = await numbers.NextAsync(DocumentType.StockAdjustment, input.Date, ct) }).Entity;
        Transitions.EnsureIn(a.Status, OperationStatus.Draft);
        a.WarehouseId = input.WarehouseId;
        a.Date = input.Date;
        a.Reason = input.Reason.Trim();
        a.Lines.Clear();
        a.Lines.AddRange(input.Lines.Select(l => new StockAdjustmentLine
        {
            VariantId = l.VariantId, LocationId = l.LocationId, LotNumber = l.LotNumber?.Trim(), ExpiryDate = l.ExpiryDate, Quantity = l.Quantity, Serials = l.Serials.ToList(),
        }));
        await db.SaveChangesAsync(ct);
        return await Handle(new GetAdjustment(a.Id), ct);
    }

    public async Task<AdjustmentDto> Handle(ValidateAdjustment c, CancellationToken ct)
    {
        var a = await db.StockAdjustments.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("StockAdjustment", c.Id);
        Transitions.EnsureIn(a.Status, OperationStatus.Draft);
        if (a.Lines.Count == 0) throw new DomainException("EMPTY_DOCUMENT", "Add at least one line.");

        var increases = a.Lines.Where(l => l.Quantity > 0).Select(l => new StockLine(l.VariantId, l.Quantity, null, l.LocationId, LotNumber: l.LotNumber, ExpiryDate: l.ExpiryDate, Serials: l.Serials, SourceLineId: l.Id)).ToList();
        var decreases = a.Lines.Where(l => l.Quantity < 0).Select(l => new StockLine(l.VariantId, -l.Quantity, l.LocationId, null, LotNumber: l.LotNumber, Serials: l.Serials, SourceLineId: l.Id)).ToList();
        if (decreases.Count > 0) await stock.PostAsync(new StockPosting(MovementType.AdjustmentOut, nameof(StockAdjustment), a.Id, a.Number, decreases, Reason: a.Reason), ct);
        if (increases.Count > 0) await stock.PostAsync(new StockPosting(MovementType.AdjustmentIn, nameof(StockAdjustment), a.Id, a.Number, increases, Reason: a.Reason), ct);

        a.Status = OperationStatus.Validated;
        a.ValidatedAt = DateTime.UtcNow;
        a.ValidatedBy = user.UserId;
        audit.Record("StockAdjustmentValidated", nameof(StockAdjustment), a.Id, new { a.Number, a.Reason, Lines = a.Lines.Count });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetAdjustment(a.Id), ct);
    }
}

// ---------- Transfers ----------

public sealed record TransferLineDto(Guid? Id, Guid VariantId, string? Sku, string? Name, Guid FromLocationId, Guid ToLocationId, Guid? LotId, string? LotNumber, decimal Quantity, IReadOnlyList<string> Serials);

public sealed record TransferDto(Guid? Id, string? Number, Guid FromWarehouseId, Guid ToWarehouseId, DateOnly Date, string? Notes, OperationStatus Status, IReadOnlyList<TransferLineDto> Lines);

public sealed record ListTransfers(PageRequest Page) : IQuery<PagedResult<OperationRow>>;

public sealed record GetTransfer(Guid Id) : IQuery<TransferDto>;

public sealed record SaveTransfer(TransferDto Transfer) : ICommand<TransferDto>;

public sealed record ValidateTransfer(Guid Id) : ICommand<TransferDto>;

internal sealed class TransferHandlers(IAppDbContext db, INumberSequence numbers, IStockEngine stock, IAuditTrail audit)
    : IQueryHandler<ListTransfers, PagedResult<OperationRow>>, IQueryHandler<GetTransfer, TransferDto>, ICommandHandler<SaveTransfer, TransferDto>, ICommandHandler<ValidateTransfer, TransferDto>
{
    public Task<PagedResult<OperationRow>> Handle(ListTransfers q, CancellationToken ct)
    {
        var src = db.StockTransfers.AsNoTracking();
        if (q.Page.Like is { } like) src = src.Where(a => EF.Functions.ILike(a.Number, like));
        return (from t in src
                join f in db.Warehouses on t.FromWarehouseId equals f.Id
                join to in db.Warehouses on t.ToWarehouseId equals to.Id
                orderby t.CreatedAt descending
                select new OperationRow(t.Id, t.Number, t.Date, f.Name, to.Name, t.Notes, t.Status, t.Lines.Count)).ToPageAsync(q.Page, ct);
    }

    public async Task<TransferDto> Handle(GetTransfer q, CancellationToken ct)
    {
        var t = await db.StockTransfers.AsNoTracking().Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == q.Id, ct) ?? throw new NotFoundException("StockTransfer", q.Id);
        var ids = t.Lines.Select(l => l.VariantId).ToList();
        var variants = await db.Variants.AsNoTracking().Where(v => ids.Contains(v.Id)).Select(v => new { v.Id, v.Sku, Name = v.Product!.Name }).ToDictionaryAsync(v => v.Id, ct);
        var lotIds = t.Lines.Where(l => l.LotId != null).Select(l => l.LotId!.Value).ToList();
        var lots = await db.Lots.AsNoTracking().Where(l => lotIds.Contains(l.Id)).ToDictionaryAsync(l => l.Id, l => l.LotNumber, ct);
        return new TransferDto(t.Id, t.Number, t.FromWarehouseId, t.ToWarehouseId, t.Date, t.Notes, t.Status,
            t.Lines.Select(l => new TransferLineDto(l.Id, l.VariantId, variants.GetValueOrDefault(l.VariantId)?.Sku, variants.GetValueOrDefault(l.VariantId)?.Name,
                l.FromLocationId, l.ToLocationId, l.LotId, l.LotId is { } lid ? lots.GetValueOrDefault(lid) : null, l.Quantity, l.Serials)).ToList());
    }

    public async Task<TransferDto> Handle(SaveTransfer c, CancellationToken ct)
    {
        var input = c.Transfer;
        var t = input.Id is { } id
            ? await db.StockTransfers.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("StockTransfer", id)
            : db.StockTransfers.Add(new StockTransfer { Number = await numbers.NextAsync(DocumentType.StockTransfer, input.Date, ct) }).Entity;
        Transitions.EnsureIn(t.Status, OperationStatus.Draft);
        // Same warehouse is allowed (e.g. shelf -> quarantine); only a move onto the very same location is meaningless.
        if (input.Lines.Any(l => l.FromLocationId == l.ToLocationId)) throw new DomainException("SAME_LOCATION", "Origin and destination locations must differ.");
        t.FromWarehouseId = input.FromWarehouseId;
        t.ToWarehouseId = input.ToWarehouseId;
        t.Date = input.Date;
        t.Notes = input.Notes;
        t.Lines.Clear();
        t.Lines.AddRange(input.Lines.Select(l => new StockTransferLine
        {
            VariantId = l.VariantId, FromLocationId = l.FromLocationId, ToLocationId = l.ToLocationId, LotId = l.LotId, Quantity = l.Quantity, Serials = l.Serials.ToList(),
        }));
        await db.SaveChangesAsync(ct);
        return await Handle(new GetTransfer(t.Id), ct);
    }

    public async Task<TransferDto> Handle(ValidateTransfer c, CancellationToken ct)
    {
        var t = await db.StockTransfers.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("StockTransfer", c.Id);
        Transitions.EnsureIn(t.Status, OperationStatus.Draft);
        if (t.Lines.Count == 0) throw new DomainException("EMPTY_DOCUMENT", "Add at least one line.");
        if (t.Lines.Any(l => l.FromLocationId == l.ToLocationId)) throw new DomainException("SAME_LOCATION", "Origin and destination locations must differ.");
        await stock.PostAsync(new StockPosting(MovementType.Transfer, nameof(StockTransfer), t.Id, t.Number,
            t.Lines.Select(l => new StockLine(l.VariantId, l.Quantity, l.FromLocationId, l.ToLocationId, l.LotId, Serials: l.Serials, SourceLineId: l.Id)).ToList()), ct);
        t.Status = OperationStatus.Validated;
        t.ValidatedAt = DateTime.UtcNow;
        audit.Record("StockTransferValidated", nameof(StockTransfer), t.Id, new { t.Number });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetTransfer(t.Id), ct);
    }
}

// ---------- Inventory counts ----------

public sealed record CountLineDto(Guid Id, Guid VariantId, string Sku, string Name, Guid LocationId, string LocationCode, Guid? LotId, string? LotNumber,
    DateOnly? ExpiryDate, decimal ExpectedQty, decimal? CountedQty);

public sealed record CountDto(Guid Id, string Number, Guid WarehouseId, string WarehouseName, CountScope Scope, CountStatus Status, DateTime OpenedAt, string? Notes, IReadOnlyList<CountLineDto> Lines);

public sealed record ListCounts(PageRequest Page) : IQuery<PagedResult<OperationRow>>;

public sealed record GetCount(Guid Id) : IQuery<CountDto>;

public sealed record OpenCount(Guid WarehouseId, CountScope Scope, string? Notes) : ICommand<CountDto>;

/// <summary>Scan or manual entry: adds to (or sets) the counted quantity of a variant/lot at a location.</summary>
public sealed record RecordCount(Guid CountId, Guid VariantId, Guid LocationId, string? LotNumber, DateOnly? ExpiryDate, decimal Quantity, bool Replace) : ICommand<CountLineDto>;

public sealed record ValidateCount(Guid Id) : ICommand<CountDto>;

public sealed record CancelCount(Guid Id) : ICommand<CountDto>;

internal sealed class CountHandlers(IAppDbContext db, INumberSequence numbers, IStockEngine stock, IAuditTrail audit)
    : IQueryHandler<ListCounts, PagedResult<OperationRow>>, IQueryHandler<GetCount, CountDto>, ICommandHandler<OpenCount, CountDto>,
        ICommandHandler<RecordCount, CountLineDto>, ICommandHandler<ValidateCount, CountDto>, ICommandHandler<CancelCount, CountDto>
{
    public Task<PagedResult<OperationRow>> Handle(ListCounts q, CancellationToken ct) =>
        db.InventoryCounts.AsNoTracking().OrderByDescending(c => c.OpenedAt)
            .Select(c => new OperationRow(c.Id, c.Number, DateOnly.FromDateTime(c.OpenedAt), c.Warehouse!.Name, c.Scope.ToString(), c.Notes, c.Status == CountStatus.Open ? OperationStatus.Draft : c.Status == CountStatus.Validated ? OperationStatus.Validated : OperationStatus.Cancelled, c.Lines.Count))
            .ToPageAsync(q.Page, ct);

    public async Task<CountDto> Handle(GetCount q, CancellationToken ct)
    {
        var c = await db.InventoryCounts.AsNoTracking().Include(x => x.Warehouse).FirstOrDefaultAsync(x => x.Id == q.Id, ct) ?? throw new NotFoundException("InventoryCount", q.Id);
        var lines = await (from l in db.InventoryCountLines.AsNoTracking()
                           join v in db.Variants on l.VariantId equals v.Id
                           join loc in db.Locations on l.LocationId equals loc.Id
                           where l.CountId == c.Id
                           orderby loc.Code, v.Sku
                           select new CountLineDto(l.Id, l.VariantId, v.Sku, v.Name == null ? v.Product!.Name : v.Product!.Name + " — " + v.Name, l.LocationId, loc.Code,
                               l.LotId, l.LotNumber, l.ExpiryDate, l.ExpectedQty, l.CountedQty)).ToListAsync(ct);
        return new CountDto(c.Id, c.Number, c.WarehouseId, c.Warehouse!.Name, c.Scope, c.Status, c.OpenedAt, c.Notes, lines);
    }

    public async Task<CountDto> Handle(OpenCount c, CancellationToken ct)
    {
        if (await db.InventoryCounts.AnyAsync(x => x.WarehouseId == c.WarehouseId && x.Status == CountStatus.Open, ct))
        {
            throw new ConflictException("COUNT_ALREADY_OPEN", "A count is already open for this warehouse.");
        }

        var count = db.InventoryCounts.Add(new InventoryCount
        {
            Number = await numbers.NextAsync(DocumentType.InventoryCount, DateOnly.FromDateTime(DateTime.UtcNow), ct),
            WarehouseId = c.WarehouseId, Scope = c.Scope, OpenedAt = DateTime.UtcNow, Notes = c.Notes,
        }).Entity;

        // Snapshot of the book quantities: the lines to count. The expected quantity is refreshed at validation.
        if (c.Scope == CountScope.Full)
        {
            var levels = await (from l in db.StockLevels
                                join loc in db.Locations on l.LocationId equals loc.Id
                                join lot in db.Lots on l.LotId equals lot.Id into lots
                                from lot in lots.DefaultIfEmpty()
                                where loc.WarehouseId == c.WarehouseId && l.OnHand > 0
                                select new { l.VariantId, l.LocationId, l.LotId, LotNumber = lot != null ? lot.LotNumber : null, Expiry = lot != null ? lot.ExpiryDate : null, l.OnHand })
                .ToListAsync(ct);
            count.Lines.AddRange(levels.Select(l => new InventoryCountLine
            {
                VariantId = l.VariantId, LocationId = l.LocationId, LotId = l.LotId, LotNumber = l.LotNumber, ExpiryDate = l.Expiry, ExpectedQty = l.OnHand,
            }));
        }

        await db.SaveChangesAsync(ct);
        return await Handle(new GetCount(count.Id), ct);
    }

    public async Task<CountLineDto> Handle(RecordCount c, CancellationToken ct)
    {
        var count = await db.InventoryCounts.FirstOrDefaultAsync(x => x.Id == c.CountId, ct) ?? throw new NotFoundException("InventoryCount", c.CountId);
        if (count.Status != CountStatus.Open) throw new DomainException("COUNT_CLOSED", "This count is closed.");
        if (c.Quantity < 0) throw new DomainException("NEGATIVE_QUANTITY", "Counted quantity cannot be negative.");
        var lotNumber = string.IsNullOrWhiteSpace(c.LotNumber) ? null : c.LotNumber.Trim();
        var lot = lotNumber is null ? null : await db.Lots.FirstOrDefaultAsync(l => l.VariantId == c.VariantId && l.LotNumber == lotNumber, ct);

        var line = await db.InventoryCountLines.FirstOrDefaultAsync(l => l.CountId == c.CountId && l.VariantId == c.VariantId && l.LocationId == c.LocationId
            && (lot != null ? l.LotId == lot.Id : l.LotNumber == lotNumber), ct);
        if (line is null)
        {
            // Not in the book: for a partial count, take the current quantity as the expected one.
            var expected = count.Scope == CountScope.Partial
                ? await db.StockLevels.Where(l => l.VariantId == c.VariantId && l.LocationId == c.LocationId && l.LotId == (lot != null ? lot.Id : null)).SumAsync(l => (decimal?)l.OnHand, ct) ?? 0
                : 0;
            line = db.InventoryCountLines.Add(new InventoryCountLine
            {
                CountId = c.CountId, VariantId = c.VariantId, LocationId = c.LocationId, LotId = lot?.Id, LotNumber = lotNumber,
                ExpiryDate = c.ExpiryDate ?? lot?.ExpiryDate, ExpectedQty = expected,
            }).Entity;
        }

        line.CountedQty = c.Replace ? c.Quantity : (line.CountedQty ?? 0) + c.Quantity;
        await db.SaveChangesAsync(ct);
        return (await Handle(new GetCount(c.CountId), ct)).Lines.First(l => l.Id == line.Id);
    }

    public async Task<CountDto> Handle(ValidateCount c, CancellationToken ct)
    {
        var count = await db.InventoryCounts.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("InventoryCount", c.Id);
        if (count.Status != CountStatus.Open) throw new DomainException("COUNT_CLOSED", "This count is closed.");

        // Full count: anything expected and not counted was not found (counted = 0).
        var lines = count.Lines.Where(l => l.CountedQty is not null || count.Scope == CountScope.Full).ToList();

        // Expected = book quantity now, i.e. the opening snapshot plus every movement posted during the count. A delivery
        // made while counting has already left the book: comparing with the frozen snapshot would post it a second time as a loss.
        var variantIds = lines.Select(l => l.VariantId).Distinct().ToList();
        var locationIds = lines.Select(l => l.LocationId).Distinct().ToList();
        var book = await db.StockLevels.AsNoTracking().Where(l => variantIds.Contains(l.VariantId) && locationIds.Contains(l.LocationId))
            .Select(l => new { l.VariantId, l.LocationId, l.LotId, l.OnHand }).ToListAsync(ct);
        foreach (var l in lines)
        {
            // A lot number unknown to the book (found during the count) has nothing expected.
            l.ExpectedQty = l.LotId is null && l.LotNumber is not null ? 0
                : book.Where(b => b.VariantId == l.VariantId && b.LocationId == l.LocationId && b.LotId == l.LotId).Sum(b => b.OnHand);
        }

        var gains = new List<StockLine>();
        var losses = new List<StockLine>();
        foreach (var l in lines)
        {
            var diff = (l.CountedQty ?? 0) - l.ExpectedQty;
            if (diff > 0) gains.Add(new StockLine(l.VariantId, diff, null, l.LocationId, l.LotId, l.LotNumber, l.ExpiryDate, SourceLineId: l.Id));
            else if (diff < 0) losses.Add(new StockLine(l.VariantId, -diff, l.LocationId, null, l.LotId, l.LotNumber, SourceLineId: l.Id));
        }

        if (losses.Count > 0) await stock.PostAsync(new StockPosting(MovementType.InventoryLoss, nameof(InventoryCount), count.Id, count.Number, losses, Reason: "Inventory"), ct);
        if (gains.Count > 0) await stock.PostAsync(new StockPosting(MovementType.InventoryGain, nameof(InventoryCount), count.Id, count.Number, gains, Reason: "Inventory"), ct);

        count.Status = CountStatus.Validated;
        count.ValidatedAt = DateTime.UtcNow;
        audit.Record("InventoryValidated", nameof(InventoryCount), count.Id, new { count.Number, Gains = gains.Count, Losses = losses.Count });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetCount(count.Id), ct);
    }

    public async Task<CountDto> Handle(CancelCount c, CancellationToken ct)
    {
        var count = await db.InventoryCounts.FirstOrDefaultAsync(x => x.Id == c.Id, ct) ?? throw new NotFoundException("InventoryCount", c.Id);
        if (count.Status != CountStatus.Open) throw new DomainException("COUNT_CLOSED", "This count is closed.");
        count.Status = CountStatus.Cancelled;
        await db.SaveChangesAsync(ct);
        return await Handle(new GetCount(count.Id), ct);
    }
}

// ---------- Lot / serial recall ----------

public sealed record RecallReceipt(DateTime At, string? DocumentNumber, string? Supplier, decimal Quantity);

public sealed record RecallDelivery(DateTime At, MovementType Type, string? DocumentNumber, Guid? CustomerId, string? Customer, decimal Quantity, string? Serial);

public sealed record RecallStock(string Warehouse, string Location, decimal OnHand);

public sealed record RecallResult(Guid LotId, string LotNumber, DateOnly? ExpiryDate, LotStatus Status, string Sku, string Product, string? Manufacturer,
    IReadOnlyList<RecallReceipt> Receipts, IReadOnlyList<RecallStock> Remaining, IReadOnlyList<RecallDelivery> Deliveries);

/// <summary>From a lot number or a serial: supplier and receipts, stock still on hand, and every customer who received it.</summary>
public sealed record RecallLot(string Code) : IQuery<IReadOnlyList<RecallResult>>;

public sealed record SetLotStatus(Guid LotId, LotStatus Status) : ICommand<Unit>;

internal sealed class RecallHandlers(IAppDbContext db, IAuditTrail audit) : IQueryHandler<RecallLot, IReadOnlyList<RecallResult>>, ICommandHandler<SetLotStatus, Unit>
{
    public async Task<IReadOnlyList<RecallResult>> Handle(RecallLot q, CancellationToken ct)
    {
        var code = q.Code.Trim();
        var bySerial = await db.SerialNumbers.AsNoTracking().Where(s => s.Serial == code).Select(s => new { s.Id, s.LotId, s.VariantId }).ToListAsync(ct);
        var lots = await db.Lots.AsNoTracking().Include(l => l.Variant!).ThenInclude(v => v.Product)
            .Where(l => l.LotNumber == code || bySerial.Select(s => s.LotId).Contains(l.Id)).ToListAsync(ct);
        var results = new List<RecallResult>();
        foreach (var lot in lots)
        {
            var movements = await db.StockMovements.AsNoTracking().Where(m => m.LotId == lot.Id).OrderBy(m => m.OccurredAt).ToListAsync(ct);
            var serials = await db.SerialNumbers.AsNoTracking().Where(s => s.LotId == lot.Id).ToDictionaryAsync(s => s.Id, s => s.Serial, ct);
            var remaining = await (from l in db.StockLevels.AsNoTracking()
                                   join loc in db.Locations on l.LocationId equals loc.Id
                                   where l.LotId == lot.Id && l.OnHand > 0
                                   select new RecallStock(loc.Warehouse!.Name, loc.Code, l.OnHand)).ToListAsync(ct);
            results.Add(new RecallResult(lot.Id, lot.LotNumber, lot.ExpiryDate, lot.Status, lot.Variant!.Sku, lot.Variant.Product!.Name, lot.Variant.Product.Manufacturer,
                movements.Where(m => m.Type == MovementType.Receipt).Select(m => new RecallReceipt(m.OccurredAt, m.SourceDocumentNumber, m.PartnerName, m.Quantity)).ToList(),
                remaining,
                movements.Where(m => m.Type is MovementType.Delivery or MovementType.PosSale or MovementType.CustomerReturn)
                    .Select(m => new RecallDelivery(m.OccurredAt, m.Type, m.SourceDocumentNumber, m.PartnerId, m.PartnerName, m.Type == MovementType.CustomerReturn ? -m.Quantity : m.Quantity,
                        m.SerialNumberId is { } sid ? serials.GetValueOrDefault(sid) : null)).ToList()));
        }

        return results;
    }

    public async Task<Unit> Handle(SetLotStatus c, CancellationToken ct)
    {
        var lot = await db.Lots.FirstOrDefaultAsync(l => l.Id == c.LotId, ct) ?? throw new NotFoundException("Lot", c.LotId);
        lot.Status = c.Status;
        audit.Record(c.Status == LotStatus.Blocked ? "LotBlocked" : "LotUnblocked", nameof(Lot), lot.Id, new { lot.LotNumber });
        await db.SaveChangesAsync(ct);
        return Unit.Value;
    }
}
