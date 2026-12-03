using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Stock;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Purchasing;

public sealed record ReceiptLineDto(
    Guid Id, Guid? PurchaseOrderLineId, Guid VariantId, string Sku, string Name, string? Barcode, bool TrackLots, bool TrackExpiry, bool TrackSerials,
    decimal OrderedQuantity, decimal ExpectedQuantity, decimal ReceivedQuantity, decimal RejectedQuantity, decimal AcceptedQuantity,
    string? LotNumber, DateOnly? ExpiryDate, Guid LocationId, decimal UnitCost, DiscrepancyType DiscrepancyType, string? DiscrepancyReason,
    Guid? PhotoFileId, IReadOnlyList<string> Serials, Guid? LotId = null);

public sealed record ReceiptDto(
    Guid Id, string Number, Guid SupplierId, string SupplierName, Guid WarehouseId, Guid? PurchaseOrderId, string? PurchaseOrderNumber, ReceiptStatus Status,
    DateOnly ReceiptDate, string? SupplierDeliveryRef, string? Notes, DateTime? ValidatedAt, decimal Expected, decimal Received, IReadOnlyList<ReceiptLineDto> Lines);

public sealed record LabelSuggestion(Guid VariantId, decimal Quantity, string? LotNumber, DateOnly? ExpiryDate);

public sealed record ReceiptValidated(ReceiptDto Receipt, IReadOnlyList<LabelSuggestion> Labels);

/// <param name="ToInvoice">Only receipts with accepted quantities not yet invoiced (nor returned): what a supplier invoice can still cover.</param>
public sealed record ListReceipts(PageRequest Page, ReceiptStatus? Status, Guid? SupplierId, Guid? PurchaseOrderId, bool ToInvoice = false) : IQuery<PagedResult<DocumentRow>>;

public sealed record GetReceipt(Guid Id) : IQuery<ReceiptDto>;

public sealed record CreateReceipt(Guid? PurchaseOrderId, Guid? SupplierId, Guid? WarehouseId, string? SupplierDeliveryRef) : ICommand<ReceiptDto>;

/// <summary>One scan: +quantity for the variant (and lot) on this receipt. Creates a line for a new lot or an unexpected product.</summary>
public sealed record ScanReceipt(Guid ReceiptId, Guid VariantId, decimal Quantity, string? LotNumber, DateOnly? ExpiryDate, string? Serial, Guid? LocationId) : ICommand<ReceiptDto>;

public sealed record UpdateReceiptLine(Guid ReceiptId, Guid LineId, decimal ReceivedQuantity, decimal RejectedQuantity, string? LotNumber, DateOnly? ExpiryDate,
    Guid LocationId, DiscrepancyType DiscrepancyType, string? DiscrepancyReason, Guid? PhotoFileId, IReadOnlyList<string> Serials, decimal UnitCost) : ICommand<ReceiptDto>;

public sealed record DeleteReceiptLine(Guid ReceiptId, Guid LineId) : ICommand<ReceiptDto>;

public sealed record UpdateReceiptHeader(Guid ReceiptId, DateOnly ReceiptDate, string? SupplierDeliveryRef, string? Notes) : ICommand<ReceiptDto>;

public sealed record ValidateReceipt(Guid Id) : ICommand<ReceiptValidated>;

public sealed record CancelReceipt(Guid Id) : ICommand<ReceiptDto>;

internal sealed class CreateReceiptValidator : AbstractValidator<CreateReceipt>
{
    public CreateReceiptValidator() => RuleFor(x => x.SupplierDeliveryRef).MaximumLength(100);
}

internal sealed class ScanReceiptValidator : AbstractValidator<ScanReceipt>
{
    public ScanReceiptValidator()
    {
        RuleFor(x => x.VariantId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.LotNumber).MaximumLength(64);
        RuleFor(x => x.Serial).MaximumLength(64);
    }
}

internal sealed class UpdateReceiptHeaderValidator : AbstractValidator<UpdateReceiptHeader>
{
    public UpdateReceiptHeaderValidator()
    {
        RuleFor(x => x.SupplierDeliveryRef).MaximumLength(100);
        RuleFor(x => x.Notes).MaximumLength(ValidationRules.Text);
    }
}

internal sealed class UpdateReceiptLineValidator : AbstractValidator<UpdateReceiptLine>
{
    public UpdateReceiptLineValidator()
    {
        RuleFor(x => x.LocationId).NotEmpty();
        RuleFor(x => x.UnitCost).GreaterThanOrEqualTo(0);
        RuleFor(x => x.LotNumber).MaximumLength(64);
        RuleFor(x => x.DiscrepancyType).IsInEnum();
        RuleFor(x => x.DiscrepancyReason).MaximumLength(ValidationRules.Text);
        RuleForEach(x => x.Serials).MaximumLength(64);
        RuleFor(x => x.ReceivedQuantity).GreaterThanOrEqualTo(0);
        RuleFor(x => x.RejectedQuantity).GreaterThanOrEqualTo(0).LessThanOrEqualTo(x => x.ReceivedQuantity);
        // The reason of a damaged / non-compliant line is enforced at validation, not here: the draft must be able
        // to store the discrepancy first so its reason field shows up and can be filled.
    }
}

internal sealed class ReceiptHandlers(IAppDbContext db, INumberSequence numbers, IStockEngine stock, IAuditTrail audit, ICurrentUser user)
    : IQueryHandler<ListReceipts, PagedResult<DocumentRow>>, IQueryHandler<GetReceipt, ReceiptDto>, ICommandHandler<CreateReceipt, ReceiptDto>,
        ICommandHandler<ScanReceipt, ReceiptDto>, ICommandHandler<UpdateReceiptLine, ReceiptDto>, ICommandHandler<DeleteReceiptLine, ReceiptDto>,
        ICommandHandler<UpdateReceiptHeader, ReceiptDto>, ICommandHandler<ValidateReceipt, ReceiptValidated>, ICommandHandler<CancelReceipt, ReceiptDto>
{
    public Task<PagedResult<DocumentRow>> Handle(ListReceipts q, CancellationToken ct)
    {
        var src = db.GoodsReceipts.AsNoTracking();
        if (q.Status is { } status) src = src.Where(r => r.Status == status);
        if (q.SupplierId is { } supplier) src = src.Where(r => r.SupplierId == supplier);
        if (q.PurchaseOrderId is { } po) src = src.Where(r => r.PurchaseOrderId == po);
        if (q.ToInvoice) src = src.Where(r => r.Lines.Any(l => l.ReceivedQuantity - l.RejectedQuantity - l.ReturnedQuantity - l.InvoicedQuantity > 0));
        if (q.Page.Like is { } like) src = src.Where(r => EF.Functions.ILike(r.Number, like) || EF.Functions.ILike(r.Supplier!.Name, like)
            || (r.SupplierDeliveryRef != null && EF.Functions.ILike(r.SupplierDeliveryRef, like)));
        return src.OrderByDescending(r => r.ReceiptDate).ThenByDescending(r => r.Number)
            .Select(r => new DocumentRow(r.Id, r.Number, r.ReceiptDate, r.SupplierId, r.Supplier!.Name, 0, r.Status.ToString(),
                r.Lines.Sum(l => l.ExpectedQuantity) == 0 ? 1 : r.Lines.Sum(l => l.ReceivedQuantity) / r.Lines.Sum(l => l.ExpectedQuantity),
                r.PurchaseOrder != null ? r.PurchaseOrder.Number : null, 0))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<ReceiptDto> Handle(GetReceipt q, CancellationToken ct)
    {
        var r = await db.GoodsReceipts.AsNoTracking().Include(x => x.Lines).Include(x => x.Supplier).Include(x => x.PurchaseOrder!).ThenInclude(p => p.Lines)
            .AsSplitQuery().FirstOrDefaultAsync(x => x.Id == q.Id, ct) ?? throw new NotFoundException("GoodsReceipt", q.Id);
        var ids = r.Lines.Select(l => l.VariantId).Distinct().ToList();
        var info = await Catalog.ProductHandlers.Project(db.Variants.AsNoTracking().Where(v => ids.Contains(v.Id))).ToDictionaryAsync(v => v.VariantId, ct);
        var ordered = r.PurchaseOrder?.Lines.ToDictionary(l => l.Id, l => l.Quantity) ?? [];
        var lines = r.Lines.OrderBy(l => info.GetValueOrDefault(l.VariantId)?.Name).ThenBy(l => l.LotNumber).Select(l =>
        {
            var v = info[l.VariantId];
            return new ReceiptLineDto(l.Id, l.PurchaseOrderLineId, l.VariantId, v.Sku, v.Name, v.Barcode, v.TrackLots, v.TrackExpiry, v.TrackSerials,
                l.PurchaseOrderLineId is { } pol ? ordered.GetValueOrDefault(pol) : 0, ExpectedFor(r.Lines, l), l.ReceivedQuantity, l.RejectedQuantity, l.AcceptedQuantity,
                l.LotNumber, l.ExpiryDate, l.LocationId, l.UnitCost, l.DiscrepancyType, l.DiscrepancyReason, l.PhotoFileId, l.Serials, l.LotId);
        }).ToList();
        // Header total from the stored values: each order line's expectation is stored once, so lots of the same order line are not counted twice.
        return new ReceiptDto(r.Id, r.Number, r.SupplierId, r.Supplier!.Name, r.WarehouseId, r.PurchaseOrderId, r.PurchaseOrder?.Number, r.Status, r.ReceiptDate,
            r.SupplierDeliveryRef, r.Notes, r.ValidatedAt, r.Lines.Sum(l => l.ExpectedQuantity), lines.Sum(l => l.ReceivedQuantity), lines);
    }

    /// <summary>
    /// What the order line still expects, shared by every receipt line (one per lot) of that order line.
    /// The expectation is stored once per order line, so the group total is the sum of the stored values.
    /// </summary>
    private static decimal ExpectedOnOrderLine(IEnumerable<GoodsReceiptLine> lines, Guid orderLineId) =>
        lines.Where(l => l.PurchaseOrderLineId == orderLineId).Sum(l => l.ExpectedQuantity);

    /// <summary>Shown on a line: what remains on its order line once the other lots of that order line are counted.</summary>
    private static decimal ExpectedFor(IReadOnlyCollection<GoodsReceiptLine> lines, GoodsReceiptLine line) =>
        line.PurchaseOrderLineId is not { } pol ? line.ExpectedQuantity
            : Math.Max(0, ExpectedOnOrderLine(lines, pol) - lines.Where(l => l.PurchaseOrderLineId == pol && l.Id != line.Id).Sum(l => l.ReceivedQuantity));

    public async Task<ReceiptDto> Handle(CreateReceipt c, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        GoodsReceipt receipt;
        if (c.PurchaseOrderId is { } poId)
        {
            // Row lock on the order: two clicks on "Receive" are serialised, so the second one finds the first draft.
            _ = await db.PurchaseOrders.FromSqlInterpolated($"SELECT p.*, p.xmin FROM purchase_orders p WHERE p.id = {poId} FOR UPDATE").AsTracking().FirstOrDefaultAsync(ct)
                ?? throw new NotFoundException("PurchaseOrder", poId);
            var po = await db.PurchaseOrders.Include(p => p.Lines).FirstAsync(p => p.Id == poId, ct);
            if (await db.GoodsReceipts.Where(r => r.PurchaseOrderId == poId && r.Status == ReceiptStatus.Draft).OrderBy(r => r.CreatedAt)
                    .Select(r => (Guid?)r.Id).FirstOrDefaultAsync(ct) is { } draftId)
            {
                // A draft already covers what is still due: reopen it instead of expecting the same quantities twice.
                return await Handle(new GetReceipt(draftId), ct);
            }

            if (po.Status is not (PurchaseOrderStatus.Confirmed or PurchaseOrderStatus.PartiallyReceived))
            {
                throw new DomainException("ORDER_NOT_RECEIVABLE", "Only a confirmed purchase order can be received.");
            }

            var location = await ReceivingLocationAsync(po.WarehouseId, ct);
            receipt = new GoodsReceipt { SupplierId = po.SupplierId, WarehouseId = po.WarehouseId, PurchaseOrderId = po.Id };
            // Expected = what is still due on the order; scanning fills the received quantities.
            receipt.Lines.AddRange(po.Lines.Where(l => l.Remaining > 0).OrderBy(l => l.Position).Select(l => new GoodsReceiptLine
            {
                PurchaseOrderLineId = l.Id, VariantId = l.VariantId, ExpectedQuantity = l.Remaining, LocationId = location, UnitCost = Math.Round(l.NetUnitPrice, 4),
            }));
        }
        else
        {
            if (!user.Can(Security.Permissions.Purchasing.ReceiveWithoutOrder))
            {
                throw new ForbiddenException("Receiving without a purchase order requires a specific permission.");
            }

            if (c.SupplierId is null || c.WarehouseId is null) throw new DomainException("SUPPLIER_REQUIRED", "Supplier and warehouse are required.");
            receipt = new GoodsReceipt { SupplierId = c.SupplierId.Value, WarehouseId = c.WarehouseId.Value };
        }

        receipt.Number = await numbers.NextAsync(DocumentType.GoodsReceipt, today, ct);
        receipt.ReceiptDate = today;
        receipt.SupplierDeliveryRef = c.SupplierDeliveryRef;
        db.GoodsReceipts.Add(receipt);
        if (receipt.WithoutOrder) audit.Record("ReceiptWithoutOrderCreated", nameof(GoodsReceipt), receipt.Id, new { receipt.Number });
        await db.SaveChangesAsync(ct);
        return await Handle(new GetReceipt(receipt.Id), ct);
    }

    /// <summary>Put-away location proposed by default: the warehouse's receiving dock, else its default location.</summary>
    private async Task<Guid> ReceivingLocationAsync(Guid warehouseId, CancellationToken ct) =>
        await db.Locations.Where(l => l.WarehouseId == warehouseId).OrderByDescending(l => l.Kind == LocationKind.Receiving).ThenByDescending(l => l.IsDefault)
            .Select(l => l.Id).FirstOrDefaultAsync(ct) is var id && id != Guid.Empty ? id : throw new DomainException("NO_LOCATION", "This warehouse has no location.");

    private async Task<GoodsReceipt> LoadDraftAsync(Guid id, CancellationToken ct)
    {
        var r = await db.GoodsReceipts.Include(x => x.Lines).FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("GoodsReceipt", id);
        if (r.Status != ReceiptStatus.Draft) throw new DomainException("DOCUMENT_LOCKED", "This receipt is already validated.");
        return r;
    }

    public async Task<ReceiptDto> Handle(ScanReceipt c, CancellationToken ct)
    {
        var r = await LoadDraftAsync(c.ReceiptId, ct);
        var lot = string.IsNullOrWhiteSpace(c.LotNumber) ? null : c.LotNumber.Trim();
        var candidates = r.Lines.Where(l => l.VariantId == c.VariantId).ToList();

        // Same lot first, then an expected line still waiting for its lot, else open a new line (new lot or unexpected product).
        var line = candidates.FirstOrDefault(l => lot != null && l.LotNumber == lot)
            ?? candidates.FirstOrDefault(l => l.LotNumber == null && (lot == null || l.ReceivedQuantity == 0))
            ?? (lot == null ? candidates.FirstOrDefault() : null);
        if (line is null)
        {
            var template = candidates.FirstOrDefault(l => l.PurchaseOrderLineId != null) ?? candidates.FirstOrDefault();
            var variant = await db.Variants.AsNoTracking().FirstAsync(v => v.Id == c.VariantId, ct);
            // A new lot of an ordered product belongs to its order line, even when the expected line was removed from the draft.
            var orderLine = template?.PurchaseOrderLineId is null && r.PurchaseOrderId is { } poId
                ? await db.PurchaseOrderLines.AsNoTracking().Where(l => l.PurchaseOrderId == poId && l.VariantId == c.VariantId)
                    .OrderByDescending(l => l.Quantity - l.ReceivedQuantity).FirstOrDefaultAsync(ct)
                : null;
            var orderLineId = template?.PurchaseOrderLineId ?? orderLine?.Id;
            line = new GoodsReceiptLine
            {
                // The order line's expectation is stored once (on its first receipt line); extra lots share it.
                VariantId = c.VariantId, PurchaseOrderLineId = orderLineId, ExpectedQuantity = orderLine?.Remaining ?? 0,
                LocationId = c.LocationId ?? template?.LocationId ?? await ReceivingLocationAsync(r.WarehouseId, ct),
                UnitCost = template?.UnitCost ?? (orderLine is null ? variant.PurchasePrice : Math.Round(orderLine.NetUnitPrice, 4)),
                DiscrepancyType = orderLineId is null ? DiscrepancyType.Excess : DiscrepancyType.None,
                DiscrepancyReason = orderLineId is null ? "Not ordered" : null,
            };
            r.Lines.Add(line);
        }

        line.LotNumber ??= lot;
        line.ExpiryDate ??= c.ExpiryDate;
        if (c.LocationId is { } loc) line.LocationId = loc;
        line.ReceivedQuantity += c.Quantity;
        if (!string.IsNullOrWhiteSpace(c.Serial) && !line.Serials.Contains(c.Serial.Trim()))
        {
            line.Serials = [.. line.Serials, c.Serial.Trim()];
        }

        await db.SaveChangesAsync(ct);
        return await Handle(new GetReceipt(r.Id), ct);
    }

    public async Task<ReceiptDto> Handle(UpdateReceiptLine c, CancellationToken ct)
    {
        var r = await LoadDraftAsync(c.ReceiptId, ct);
        var line = r.Lines.FirstOrDefault(l => l.Id == c.LineId) ?? throw new NotFoundException("GoodsReceiptLine", c.LineId);
        line.ReceivedQuantity = c.ReceivedQuantity;
        line.RejectedQuantity = c.RejectedQuantity;
        line.LotNumber = string.IsNullOrWhiteSpace(c.LotNumber) ? null : c.LotNumber.Trim();
        line.ExpiryDate = c.ExpiryDate;
        line.LocationId = c.LocationId;
        line.DiscrepancyType = c.DiscrepancyType;
        line.DiscrepancyReason = c.DiscrepancyReason;
        line.PhotoFileId = c.PhotoFileId;
        line.Serials = c.Serials.Select(s => s.Trim()).Where(s => s.Length > 0).Distinct().ToList();
        line.UnitCost = c.UnitCost;
        await db.SaveChangesAsync(ct);
        return await Handle(new GetReceipt(r.Id), ct);
    }

    public async Task<ReceiptDto> Handle(DeleteReceiptLine c, CancellationToken ct)
    {
        var r = await LoadDraftAsync(c.ReceiptId, ct);
        r.Lines.RemoveAll(l => l.Id == c.LineId);
        await db.SaveChangesAsync(ct);
        return await Handle(new GetReceipt(r.Id), ct);
    }

    public async Task<ReceiptDto> Handle(UpdateReceiptHeader c, CancellationToken ct)
    {
        var r = await LoadDraftAsync(c.ReceiptId, ct);
        r.ReceiptDate = c.ReceiptDate;
        r.SupplierDeliveryRef = c.SupplierDeliveryRef;
        r.Notes = c.Notes;
        await db.SaveChangesAsync(ct);
        return await Handle(new GetReceipt(r.Id), ct);
    }

    public async Task<ReceiptValidated> Handle(ValidateReceipt c, CancellationToken ct)
    {
        var r = await LoadDraftAsync(c.Id, ct);
        var lines = r.Lines.Where(l => l.ReceivedQuantity > 0).ToList();
        if (lines.Count == 0) throw new DomainException("NOTHING_RECEIVED", "Nothing has been received yet.");
        if (r.Lines.Any(l => l.DiscrepancyType is DiscrepancyType.Damaged or DiscrepancyType.NonCompliant && string.IsNullOrWhiteSpace(l.DiscrepancyReason)))
        {
            throw new DomainException("DISCREPANCY_REASON_REQUIRED", "A reason is required for damaged or non-compliant goods.");
        }

        var supplier = await db.Suppliers.AsNoTracking().Where(s => s.Id == r.SupplierId).Select(s => s.Name).FirstAsync(ct);

        // Discrepancies are judged per order line (all its lots together). An under-delivery is not a discrepancy:
        // the remainder stays due on the order. Missing / damaged / non-compliant are only what the user declared;
        // excess alone is derived, when the order line receives more than it still expected (or the product was not ordered).
        foreach (var l in r.Lines)
        {
            if (l.DiscrepancyType is DiscrepancyType.Missing or DiscrepancyType.Damaged or DiscrepancyType.NonCompliant) continue;
            var over = l.PurchaseOrderLineId is { } pol
                ? r.Lines.Where(x => x.PurchaseOrderLineId == pol).Sum(x => x.ReceivedQuantity) > ExpectedOnOrderLine(r.Lines, pol)
                : l.ReceivedQuantity > l.ExpectedQuantity;
            l.DiscrepancyType = over && l.ReceivedQuantity > 0 ? DiscrepancyType.Excess : DiscrepancyType.None;
        }

        var accepted = lines.Where(l => l.AcceptedQuantity > 0).ToList();
        var movements = await stock.PostAsync(new StockPosting(MovementType.Receipt, nameof(GoodsReceipt), r.Id, r.Number,
            accepted.Select(l => new StockLine(l.VariantId, l.AcceptedQuantity, null, l.LocationId, LotNumber: l.LotNumber, ExpiryDate: l.ExpiryDate,
                Serials: l.Serials.Take((int)Math.Floor(l.AcceptedQuantity)).ToList(), UnitCost: l.UnitCost, SourceLineId: l.Id)).ToList(),
            r.SupplierId, supplier), ct);

        foreach (var l in accepted)
        {
            var lineMovements = movements.Where(m => m.SourceLineId == l.Id).ToList();
            l.LotId = lineMovements.FirstOrDefault()?.LotId;
            db.GoodsReceiptLineSerials.AddRange(lineMovements.Where(m => m.SerialNumberId != null)
                .Select(m => new GoodsReceiptLineSerial { GoodsReceiptLineId = l.Id, SerialNumberId = m.SerialNumberId!.Value }));
        }

        if (r.PurchaseOrderId is { } poId)
        {
            var po = await db.PurchaseOrders.Include(p => p.Lines).FirstAsync(p => p.Id == poId, ct);
            foreach (var group in accepted.Where(l => l.PurchaseOrderLineId != null).GroupBy(l => l.PurchaseOrderLineId))
            {
                var poLine = po.Lines.First(l => l.Id == group.Key);
                poLine.ReceivedQuantity += group.Sum(l => l.AcceptedQuantity);
            }

            po.RefreshReceiptStatus();
        }

        r.Status = ReceiptStatus.Validated;
        r.ValidatedAt = DateTime.UtcNow;
        r.ValidatedBy = user.UserId;
        audit.Record("GoodsReceiptValidated", nameof(GoodsReceipt), r.Id, new
        {
            r.Number, r.PurchaseOrderId, WithoutOrder = r.WithoutOrder,
            Discrepancies = r.Lines.Where(l => l.DiscrepancyType != DiscrepancyType.None).Select(l => new { l.VariantId, l.DiscrepancyType, l.DiscrepancyReason }),
        });
        await db.SaveChangesAsync(ct);

        var labels = accepted.Select(l => new LabelSuggestion(l.VariantId, l.AcceptedQuantity, l.LotNumber, l.ExpiryDate)).ToList();
        return new ReceiptValidated(await Handle(new GetReceipt(r.Id), ct), labels);
    }

    public async Task<ReceiptDto> Handle(CancelReceipt c, CancellationToken ct)
    {
        var r = await LoadDraftAsync(c.Id, ct);
        r.Status = ReceiptStatus.Cancelled;
        await db.SaveChangesAsync(ct);
        return await Handle(new GetReceipt(r.Id), ct);
    }
}
