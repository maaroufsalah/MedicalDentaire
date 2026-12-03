using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Catalog;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Stock;

/// <summary>One line to post: an exit (From), an entry (To) or a transfer (both).</summary>
public sealed record StockLine(
    Guid VariantId,
    decimal Quantity,
    Guid? FromLocationId,
    Guid? ToLocationId,
    Guid? LotId = null,
    string? LotNumber = null,
    DateOnly? ExpiryDate = null,
    IReadOnlyList<string>? Serials = null,
    decimal? UnitCost = null,
    Guid? SourceLineId = null,
    /// <summary>Sales order line whose reservation this exit consumes first.</summary>
    Guid? ReservationLineId = null);

public sealed record StockPosting(
    MovementType Type,
    string SourceDocumentType,
    Guid SourceDocumentId,
    string? SourceNumber,
    IReadOnlyList<StockLine> Lines,
    Guid? PartnerId = null,
    string? PartnerName = null,
    string? Reason = null);

public interface IStockEngine
{
    /// <summary>Validates and posts movements, updating levels, lots, serials and CUMP in the caller's transaction.</summary>
    Task<IReadOnlyList<StockMovement>> PostAsync(StockPosting posting, CancellationToken cancellationToken);

    /// <summary>Reserves up to <paramref name="quantity"/> for an order line (FEFO). Returns what could be reserved.</summary>
    Task<decimal> ReserveAsync(Guid salesOrderLineId, Guid variantId, Guid warehouseId, decimal quantity, CancellationToken cancellationToken);

    /// <summary>Releases the active reservations of an order line (all, or up to a quantity).</summary>
    Task ReleaseAsync(Guid salesOrderLineId, decimal? quantity, CancellationToken cancellationToken);
}

internal sealed class StockEngine(IAppDbContext db, ITenantContext tenant, ICurrentUser user) : IStockEngine
{
    private static readonly MovementType[] SaleExits = [MovementType.Delivery, MovementType.PosSale];
    private static readonly MovementType[] LotCreatingEntries = [MovementType.Receipt, MovementType.AdjustmentIn, MovementType.InventoryGain, MovementType.CustomerReturn];

    private Guid TenantId => tenant.TenantId ?? throw new InvalidOperationException("No tenant in scope.");

    public async Task<IReadOnlyList<StockMovement>> PostAsync(StockPosting posting, CancellationToken ct)
    {
        var movements = new List<StockMovement>();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        // Variants and known lots are loaded once for the whole posting instead of once per line.
        var variantIds = posting.Lines.Select(l => l.VariantId).Distinct().ToList();
        var variants = await db.Variants.Include(v => v.Product).Where(v => variantIds.Contains(v.Id)).ToDictionaryAsync(v => v.Id, ct);
        var lotIds = posting.Lines.Where(l => l.LotId != null).Select(l => l.LotId!.Value).Distinct().ToList();
        if (lotIds.Count > 0) await db.Lots.Where(l => lotIds.Contains(l.Id)).LoadAsync(ct);
        var consumed = await ConsumeMatchingReservationsAsync(posting, ct);
        foreach (var line in posting.Lines.Where(l => l.Quantity != 0))
        {
            if (line.Quantity < 0) throw new DomainException("NEGATIVE_QUANTITY", "Stock lines carry positive quantities; the direction comes from the locations.");
            if (line.FromLocationId is null && line.ToLocationId is null) throw new DomainException("NO_LOCATION", "A stock line needs a source or a destination location.");

            var variant = variants.GetValueOrDefault(line.VariantId) ?? throw new NotFoundException("Variant", line.VariantId);
            var product = variant.Product!;
            var isEntryOnly = line.FromLocationId is null;
            var lot = await ResolveLotAsync(variant, product, line, isEntryOnly && LotCreatingEntries.Contains(posting.Type), ct);

            if (lot is not null && SaleExits.Contains(posting.Type))
            {
                // Medical rule: an expired or blocked lot never leaves for a customer.
                if (lot.IsExpired(today)) throw new DomainException("LOT_EXPIRED", $"Lot {lot.LotNumber} expired on {lot.ExpiryDate:yyyy-MM-dd} and cannot be sold.",
            new Dictionary<string, object?> { ["lot"] = lot.LotNumber, ["expiry"] = lot.ExpiryDate?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) });
                if (lot.Status == LotStatus.Blocked) throw new DomainException("LOT_BLOCKED", $"Lot {lot.LotNumber} is blocked.", new Dictionary<string, object?> { ["lot"] = lot.LotNumber });
            }

            var serials = await ResolveSerialsAsync(variant, product, lot, line, posting.Type, ct);
            var unitCost = line.UnitCost ?? variant.AverageCost;

            if (posting.Type == MovementType.Receipt && line.ToLocationId is not null)
            {
                await UpdateAverageCostAsync(variant, line.Quantity, unitCost, ct);
            }

            if (line.FromLocationId is { } from)
            {
                if (line.ReservationLineId is { } orderLine && line.Quantity > consumed.GetValueOrDefault(line))
                {
                    await ConsumeReservationAsync(orderLine, line.Quantity - consumed.GetValueOrDefault(line), ct);
                }
                var level = await LockLevelAsync(variant.Id, from, lot?.Id, ct);
                if (level is null || level.Available < line.Quantity)
                {
                    throw new DomainException("INSUFFICIENT_STOCK",
                        $"Not enough stock for {variant.Sku}{(lot is null ? "" : " lot " + lot.LotNumber)}: available {level?.Available ?? 0:0.###}, requested {line.Quantity:0.###}.");
                }

                level.OnHand -= line.Quantity;
                level.UpdatedAt = DateTime.UtcNow;
            }

            if (line.ToLocationId is { } to)
            {
                var level = await LockLevelAsync(variant.Id, to, lot?.Id, ct) ?? db.StockLevels.Add(new StockLevel
                {
                    TenantId = TenantId, VariantId = variant.Id, LocationId = to, LotId = lot?.Id,
                }).Entity;
                level.OnHand += line.Quantity;
                level.UpdatedAt = DateTime.UtcNow;
            }

            // Serialised items get one movement per serial so recall can follow each unit.
            var parts = serials.Count > 0 ? serials.Select(s => ((Guid?)s.Id, 1m)).ToList() : [((Guid?)null, line.Quantity)];
            foreach (var (serialId, quantity) in parts)
            {
                movements.Add(db.StockMovements.Add(new StockMovement
                {
                    TenantId = TenantId, VariantId = variant.Id, LotId = lot?.Id, SerialNumberId = serialId,
                    FromLocationId = line.FromLocationId, ToLocationId = line.ToLocationId, Quantity = quantity, UnitCost = unitCost,
                    Type = posting.Type, SourceDocumentType = posting.SourceDocumentType, SourceDocumentId = posting.SourceDocumentId,
                    SourceLineId = line.SourceLineId, SourceDocumentNumber = posting.SourceNumber, PartnerId = posting.PartnerId,
                    PartnerName = posting.PartnerName, Reason = posting.Reason, OccurredAt = DateTime.UtcNow, UserId = user.UserId,
                }).Entity);
            }
        }

        await db.SaveChangesAsync(ct);
        return movements;
    }

    private async Task<Lot?> ResolveLotAsync(ProductVariant variant, Product product, StockLine line, bool mayCreate, CancellationToken ct)
    {
        if (!product.TrackLots && !product.TrackExpiry)
        {
            return null;
        }

        if (line.LotId is { } lotId)
        {
            return db.Lots.Local.FirstOrDefault(l => l.Id == lotId && l.VariantId == variant.Id)
                ?? await db.Lots.FirstOrDefaultAsync(l => l.Id == lotId && l.VariantId == variant.Id, ct) ?? throw new NotFoundException("Lot", lotId);
        }

        var number = line.LotNumber?.Trim();
        if (string.IsNullOrEmpty(number))
        {
            // Expiry-only products (no lot number on the box) get a lot named after the expiry date.
            if (!product.TrackLots && line.ExpiryDate is { } exp) number = exp.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
            else throw new DomainException("LOT_REQUIRED", $"{variant.Sku}: a lot number is required.", new Dictionary<string, object?> { ["sku"] = variant.Sku });
        }

        var lot = await db.Lots.FirstOrDefaultAsync(l => l.VariantId == variant.Id && l.LotNumber == number, ct);
        if (lot is not null)
        {
            if (line.ExpiryDate is { } e && lot.ExpiryDate is { } known && e != known)
            {
                throw new DomainException("LOT_EXPIRY_MISMATCH", $"Lot {number} is already known with expiry {known:yyyy-MM-dd}.",
                new Dictionary<string, object?> { ["lot"] = number, ["expiry"] = known.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) });
            }

            lot.ExpiryDate ??= line.ExpiryDate;
            return lot;
        }

        if (!mayCreate) throw new DomainException("LOT_UNKNOWN", $"Lot {number} does not exist for {variant.Sku}.", new Dictionary<string, object?> { ["lot"] = number, ["sku"] = variant.Sku });
        if (product.TrackExpiry && line.ExpiryDate is null) throw new DomainException("EXPIRY_REQUIRED", $"{variant.Sku}: an expiry date is required for lot {number}.", new Dictionary<string, object?> { ["sku"] = variant.Sku, ["lot"] = number });
        return db.Lots.Add(new Lot { TenantId = TenantId, VariantId = variant.Id, LotNumber = number, ExpiryDate = line.ExpiryDate }).Entity;
    }

    private async Task<List<SerialNumber>> ResolveSerialsAsync(ProductVariant variant, Product product, Lot? lot, StockLine line, MovementType type, CancellationToken ct)
    {
        if (!product.TrackSerials) return [];
        var serials = (line.Serials ?? []).Select(s => s.Trim()).Where(s => s.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        if (line.Quantity != Math.Floor(line.Quantity) || serials.Count != (int)line.Quantity)
        {
            throw new DomainException("SERIALS_REQUIRED", $"{variant.Sku}: {line.Quantity:0} serial number(s) expected, {serials.Count} given.",
                new Dictionary<string, object?> { ["sku"] = variant.Sku, ["expected"] = line.Quantity, ["given"] = serials.Count });
        }

        var existing = await db.SerialNumbers.Where(s => s.VariantId == variant.Id && serials.Contains(s.Serial)).ToListAsync(ct);
        var result = new List<SerialNumber>();
        foreach (var serial in serials)
        {
            var row = existing.FirstOrDefault(s => s.Serial == serial);
            if (line.FromLocationId is { } from)
            {
                if (row is null || row.Status != SerialStatus.InStock || row.LocationId != from)
                {
                    throw new DomainException("SERIAL_NOT_IN_STOCK", $"Serial {serial} is not in stock at this location.", new Dictionary<string, object?> { ["serial"] = serial });
                }
            }
            else if (row is null)
            {
                row = db.SerialNumbers.Add(new SerialNumber { TenantId = TenantId, VariantId = variant.Id, LotId = lot?.Id, Serial = serial }).Entity;
            }
            else if (row.Status == SerialStatus.InStock)
            {
                throw new DomainException("SERIAL_DUPLICATE", $"Serial {serial} is already in stock.", new Dictionary<string, object?> { ["serial"] = serial });
            }

            row.LocationId = line.ToLocationId;
            row.Status = line.ToLocationId is not null ? SerialStatus.InStock
                : type is MovementType.Delivery or MovementType.PosSale ? SerialStatus.Delivered
                : type == MovementType.SupplierReturn ? SerialStatus.Returned : SerialStatus.Scrapped;
            result.Add(row);
        }

        return result;
    }

    /// <summary>CUMP: (quantity in stock × average cost + received quantity × unit cost) / new quantity, per variant across warehouses.</summary>
    private async Task UpdateAverageCostAsync(ProductVariant variant, decimal quantity, decimal unitCost, CancellationToken ct)
    {
        // Levels already touched in this unit of work (e.g. an earlier line of the same receipt for another lot) are not
        // saved yet: take them from the change tracker, and only the others from the database.
        var local = db.StockLevels.Local.Where(l => l.VariantId == variant.Id).ToList();
        var localIds = local.Select(l => l.Id).ToList();
        var onHand = (await db.StockLevels.Where(l => l.VariantId == variant.Id && !localIds.Contains(l.Id)).SumAsync(l => (decimal?)l.OnHand, ct) ?? 0)
            + local.Sum(l => l.OnHand);
        variant.AverageCost = onHand <= 0
            ? unitCost
            : Math.Round(((onHand * variant.AverageCost) + (quantity * unitCost)) / (onHand + quantity), 4, MidpointRounding.AwayFromZero);
    }

    /// <summary>Row lock on the level (FOR UPDATE) so two concurrent exits can never both take the last unit.</summary>
    private async Task<StockLevel?> LockLevelAsync(Guid variantId, Guid locationId, Guid? lotId, CancellationToken ct)
    {
        var tracked = db.StockLevels.Local.FirstOrDefault(l => l.VariantId == variantId && l.LocationId == locationId && l.LotId == lotId);
        if (tracked is not null) return tracked;
        var lot = lotId ?? Guid.Empty;
        return await db.StockLevels
            .FromSqlInterpolated($"SELECT * FROM stock_levels WHERE tenant_id = {TenantId} AND variant_id = {variantId} AND location_id = {locationId} AND COALESCE(lot_id, '00000000-0000-0000-0000-000000000000'::uuid) = {lot} FOR UPDATE")
            .AsTracking().FirstOrDefaultAsync(ct);
    }

    public async Task<decimal> ReserveAsync(Guid salesOrderLineId, Guid variantId, Guid warehouseId, decimal quantity, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var candidates = await (from l in db.StockLevels
                                join loc in db.Locations on l.LocationId equals loc.Id
                                join lot in db.Lots on l.LotId equals lot.Id into lots
                                from lot in lots.DefaultIfEmpty()
                                where l.VariantId == variantId && loc.WarehouseId == warehouseId && loc.Kind != LocationKind.Quarantine
                                      && l.OnHand - l.Reserved > 0
                                      && (lot == null || (lot.Status == LotStatus.Active && (lot.ExpiryDate == null || lot.ExpiryDate >= today)))
                                // Same FEFO-then-FIFO order as the delivery proposal, so what is reserved is what gets proposed.
                                orderby lot == null ? DateOnly.MaxValue : lot.ExpiryDate ?? DateOnly.MaxValue, lot == null ? DateTime.MaxValue : lot.CreatedAt
                                select l.Id).ToListAsync(ct);

        var remaining = quantity;
        foreach (var id in candidates)
        {
            if (remaining <= 0) break;
            var level = await db.StockLevels.FromSqlInterpolated($"SELECT * FROM stock_levels WHERE id = {id} FOR UPDATE").AsTracking().FirstAsync(ct);
            var take = Math.Min(level.Available, remaining);
            if (take <= 0) continue;
            level.Reserved += take;
            remaining -= take;
            db.StockReservations.Add(new StockReservation
            {
                StockLevelId = level.Id, VariantId = variantId, WarehouseId = warehouseId, SalesOrderLineId = salesOrderLineId, Quantity = take,
            });
        }

        await db.SaveChangesAsync(ct);
        return quantity - remaining;
    }

    public async Task ReleaseAsync(Guid salesOrderLineId, decimal? quantity, CancellationToken ct)
    {
        var remaining = quantity ?? decimal.MaxValue;
        foreach (var r in await db.StockReservations.Where(r => r.SalesOrderLineId == salesOrderLineId && r.Status == ReservationStatus.Active).ToListAsync(ct))
        {
            if (remaining <= 0) break;
            var level = await db.StockLevels.FromSqlInterpolated($"SELECT * FROM stock_levels WHERE id = {r.StockLevelId} FOR UPDATE").AsTracking().FirstAsync(ct);
            var release = Math.Min(r.Quantity, remaining);
            level.Reserved -= release;
            r.Quantity -= release;
            remaining -= release;
            if (r.Quantity == 0) r.Status = ReservationStatus.Released;
        }

        await db.SaveChangesAsync(ct);
    }

    /// <summary>
    /// Before a delivery exit, free the order line's reservations so its own reserved units are available to it.
    /// First pass, over the whole posting: each exit consumes the reservation held on its own level (same
    /// location and lot). Doing it line by line instead let an exit of a lot that was not reserved (the picker
    /// took another lot) release the reservation of a lot still to leave in the same posting, which then lacked
    /// stock. Returns the quantity consumed per line.
    /// </summary>
    private async Task<Dictionary<StockLine, decimal>> ConsumeMatchingReservationsAsync(StockPosting posting, CancellationToken ct)
    {
        var consumed = new Dictionary<StockLine, decimal>(ReferenceEqualityComparer.Instance);
        var exits = posting.Lines.Where(l => l.ReservationLineId != null && l.FromLocationId != null && l.Quantity > 0).ToList();
        if (exits.Count == 0) return consumed;

        var orderLines = exits.Select(l => l.ReservationLineId!.Value).Distinct().ToList();
        var reservations = await (from r in db.StockReservations
                                  join l in db.StockLevels on r.StockLevelId equals l.Id
                                  where orderLines.Contains(r.SalesOrderLineId) && r.Status == ReservationStatus.Active
                                  select new { r.Id, r.SalesOrderLineId, l.LocationId, l.LotId }).ToListAsync(ct);
        foreach (var line in exits)
        {
            var matching = reservations.Where(r => r.SalesOrderLineId == line.ReservationLineId && r.LocationId == line.FromLocationId && r.LotId == line.LotId)
                .Select(r => r.Id).ToList();
            if (matching.Count == 0) continue;
            consumed[line] = await ConsumeAsync(await db.StockReservations.Where(r => matching.Contains(r.Id)).OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).ToListAsync(ct), line.Quantity, ct);
        }

        return consumed;
    }

    /// <summary>
    /// Second pass, for the part of an exit not covered by a reservation on its own level: the picker may take a
    /// different lot than the one allocated, and the reservation is released anyway so stock is never held twice.
    /// </summary>
    private async Task ConsumeReservationAsync(Guid orderLineId, decimal quantity, CancellationToken ct) =>
        await ConsumeAsync(await db.StockReservations.Where(r => r.SalesOrderLineId == orderLineId && r.Status == ReservationStatus.Active)
            .OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).ToListAsync(ct), quantity, ct);

    private async Task<decimal> ConsumeAsync(IReadOnlyList<StockReservation> reservations, decimal quantity, CancellationToken ct)
    {
        var remaining = quantity;
        foreach (var r in reservations.Where(r => r.Status == ReservationStatus.Active))
        {
            if (remaining <= 0) break;
            var level = await db.StockLevels.FromSqlInterpolated($"SELECT * FROM stock_levels WHERE id = {r.StockLevelId} FOR UPDATE").AsTracking().FirstAsync(ct);
            var take = Math.Min(r.Quantity, remaining);
            level.Reserved -= take;
            r.Quantity -= take;
            remaining -= take;
            if (r.Quantity == 0) r.Status = ReservationStatus.Consumed;
        }

        return quantity - remaining;
    }
}
