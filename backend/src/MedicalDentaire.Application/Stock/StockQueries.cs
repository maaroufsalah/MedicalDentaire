using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Stock;

public enum StockState { Ok, Low, Out }

public sealed record StockRow(Guid VariantId, Guid ProductId, string Sku, string Name, decimal OnHand, decimal Reserved, decimal Available,
    decimal MinStock, decimal MaxStock, decimal AverageCost, decimal Value, StockState State);

public sealed record StockDetail(Guid LevelId, Guid WarehouseId, string Warehouse, Guid LocationId, string Location, Guid? LotId, string? LotNumber,
    DateOnly? ExpiryDate, decimal OnHand, decimal Reserved);

public sealed record MovementRow(Guid Id, DateTime OccurredAt, MovementType Type, string Sku, string Name, string? LotNumber, string? Serial,
    string? From, string? To, decimal Quantity, decimal UnitCost, string SourceDocumentType, Guid SourceDocumentId, string? SourceNumber, string? PartnerName, string? Reason, string? UserName,
    Guid? UserId = null, string? UserRole = null, Guid ProductId = default, string? Unit = null, string? FromLabel = null, string? ToLabel = null, DateOnly? ExpiryDate = null);

/// <summary>Filters of the stock journal (product, lot, warehouse, user, movement type, period).</summary>
public sealed record MovementFilter(Guid? VariantId = null, Guid? ProductId = null, MovementType? Type = null, Guid? LotId = null, string? Lot = null,
    Guid? WarehouseId = null, Guid? UserId = null, DateOnly? From = null, DateOnly? To = null);

public sealed record LotRow(Guid Id, Guid VariantId, string Sku, string Name, string LotNumber, DateOnly? ExpiryDate, LotStatus Status, decimal OnHand);

public sealed record ExpiryAlert(Guid LotId, string Sku, string Name, string LotNumber, DateOnly ExpiryDate, int DaysLeft, decimal OnHand);

public sealed record StockAlerts(IReadOnlyList<StockRow> OutOfStock, IReadOnlyList<StockRow> LowStock, IReadOnlyList<ExpiryAlert> Expiring);

public sealed record ListStock(PageRequest Page, Guid? WarehouseId, Guid? CategoryId, StockState? State) : IQuery<PagedResult<StockRow>>;

public sealed record GetVariantStock(Guid VariantId, Guid? WarehouseId) : IQuery<IReadOnlyList<StockDetail>>;

public sealed record ListMovements(PageRequest Page, MovementFilter Filter) : IQuery<PagedResult<MovementRow>>;

/// <summary>People who posted stock movements (user filter of the journal), without requiring the Users permission.</summary>
public sealed record ListMovementActors : IQuery<IReadOnlyList<Option>>;

/// <summary>Same filters as the journal, without paging (capped), for the Excel export.</summary>
public sealed record ExportMovements(PageRequest Page, MovementFilter Filter) : IQuery<IReadOnlyList<MovementRow>>;

public sealed record ListLots(PageRequest Page, Guid? VariantId, bool InStockOnly) : IQuery<PagedResult<LotRow>>;

public sealed record GetStockAlerts(int ExpiryDays = 90) : IQuery<StockAlerts>;

public sealed record StockValuation(decimal Total, int VariantsInStock);

public sealed record GetStockValuation(Guid? WarehouseId) : IQuery<StockValuation>;

/// <summary>Serial numbers in stock for a variant, optionally at one location and of one lot (to pick the units leaving).</summary>
public sealed record ListSerialsInStock(Guid VariantId, Guid? LocationId, Guid? LotId) : IQuery<IReadOnlyList<string>>;

internal sealed class StockQueryHandlers(IAppDbContext db)
    : IQueryHandler<ListStock, PagedResult<StockRow>>, IQueryHandler<GetVariantStock, IReadOnlyList<StockDetail>>, IQueryHandler<ListMovements, PagedResult<MovementRow>>,
        IQueryHandler<ListLots, PagedResult<LotRow>>, IQueryHandler<GetStockAlerts, StockAlerts>, IQueryHandler<GetStockValuation, StockValuation>,
        IQueryHandler<ListSerialsInStock, IReadOnlyList<string>>, IQueryHandler<ExportMovements, IReadOnlyList<MovementRow>>,
        IQueryHandler<ListMovementActors, IReadOnlyList<Option>>
{
    public async Task<IReadOnlyList<string>> Handle(ListSerialsInStock q, CancellationToken ct)
    {
        var src = db.SerialNumbers.AsNoTracking().Where(s => s.VariantId == q.VariantId && s.Status == SerialStatus.InStock);
        if (q.LocationId is { } location) src = src.Where(s => s.LocationId == location);
        if (q.LotId is { } lot) src = src.Where(s => s.LotId == lot);
        return await src.OrderBy(s => s.Serial).Select(s => s.Serial).Take(500).ToListAsync(ct);
    }

    /// <summary>
    /// Member-initialised projection: EF can filter and sort on its members (it cannot on a record built
    /// through its constructor), so every filter runs in SQL before the final DTO mapping.
    /// </summary>
    private sealed class StockData
    {
        public Guid VariantId { get; init; }
        public Guid ProductId { get; init; }
        public string Sku { get; init; } = "";
        public string Name { get; init; } = "";
        public decimal OnHand { get; init; }
        public decimal Reserved { get; init; }
        public decimal Available { get; init; }
        public decimal MinStock { get; init; }
        public decimal MaxStock { get; init; }
        public decimal AverageCost { get; init; }
        public decimal Value { get; init; }
        public StockState State { get; init; }
    }

    private static IQueryable<StockRow> ToRows(IQueryable<StockData> data) =>
        data.Select(r => new StockRow(r.VariantId, r.ProductId, r.Sku, r.Name, r.OnHand, r.Reserved, r.Available, r.MinStock, r.MaxStock, r.AverageCost, r.Value, r.State));

    /// <summary>Per-variant totals, optionally restricted to one warehouse.</summary>
    private IQueryable<StockData> StockRows(Guid? warehouseId)
    {
        var levels = db.StockLevels.AsNoTracking();
        if (warehouseId is { } w) levels = levels.Where(l => db.Locations.Any(loc => loc.Id == l.LocationId && loc.WarehouseId == w));
        var totals = levels.GroupBy(l => l.VariantId).Select(g => new { VariantId = g.Key, OnHand = g.Sum(x => x.OnHand), Reserved = g.Sum(x => x.Reserved) });

        return from v in db.Variants.AsNoTracking()
               join t in totals on v.Id equals t.VariantId into tt
               from t in tt.DefaultIfEmpty()
               // COALESCE rather than "t == null ? 0 : ...": EF cannot translate the null test on the grouped
               // subquery once callers filter or aggregate on these columns (valuation, alerts).
               let onHand = (decimal?)t.OnHand ?? 0
               let reserved = (decimal?)t.Reserved ?? 0
               select new StockData
               {
                   VariantId = v.Id, ProductId = v.ProductId, Sku = v.Sku, Name = v.Name == null ? v.Product!.Name : v.Product!.Name + " — " + v.Name,
                   OnHand = onHand, Reserved = reserved, Available = onHand - reserved, MinStock = v.MinStock, MaxStock = v.MaxStock, AverageCost = v.AverageCost,
                   Value = onHand * v.AverageCost,
                   State = onHand - reserved <= 0 ? StockState.Out : onHand - reserved <= v.MinStock ? StockState.Low : StockState.Ok,
               };
    }

    public Task<PagedResult<StockRow>> Handle(ListStock q, CancellationToken ct)
    {
        var rows = StockRows(q.WarehouseId);
        if (q.CategoryId is { } cat) rows = rows.Where(r => db.Products.Any(p => p.Id == r.ProductId && (p.CategoryId == cat || p.Category!.ParentId == cat)));
        if (q.State is { } state) rows = rows.Where(r => r.State == state);
        if (q.Page.Like is { } like)
        {
            var exact = q.Page.Q!.Trim();
            rows = rows.Where(r => EF.Functions.ILike(r.Sku, like) || EF.Functions.ILike(r.Name, like) || db.Barcodes.Any(b => b.VariantId == r.VariantId && b.Code == exact));
        }

        rows = (q.Page.SortBy, q.Page.Descending) switch
        {
            ("onHand", false) => rows.OrderBy(r => r.OnHand),
            ("onHand", true) => rows.OrderByDescending(r => r.OnHand),
            ("value", false) => rows.OrderBy(r => r.Value),
            ("value", true) => rows.OrderByDescending(r => r.Value),
            (_, true) => rows.OrderByDescending(r => r.Name),
            _ => rows.OrderBy(r => r.Name),
        };
        return ToRows(rows).ToPageAsync(q.Page, ct);
    }

    public async Task<IReadOnlyList<StockDetail>> Handle(GetVariantStock q, CancellationToken ct) =>
        await (from l in db.StockLevels.AsNoTracking()
               join loc in db.Locations on l.LocationId equals loc.Id
               join w in db.Warehouses on loc.WarehouseId equals w.Id
               join lot in db.Lots on l.LotId equals lot.Id into lots
               from lot in lots.DefaultIfEmpty()
               where l.VariantId == q.VariantId && l.OnHand > 0 && (q.WarehouseId == null || w.Id == q.WarehouseId)
               orderby lot == null ? DateOnly.MaxValue : lot.ExpiryDate ?? DateOnly.MaxValue, w.Name, loc.Code
               select new StockDetail(l.Id, w.Id, w.Name, loc.Id, loc.Code, l.LotId, lot != null ? lot.LotNumber : null, lot != null ? lot.ExpiryDate : null, l.OnHand, l.Reserved))
            .ToListAsync(ct);

    public Task<PagedResult<MovementRow>> Handle(ListMovements q, CancellationToken ct) => Movements(q.Filter, q.Page).ToPageAsync(q.Page, ct);

    public async Task<IReadOnlyList<Option>> Handle(ListMovementActors q, CancellationToken ct) =>
        await db.Users.AsNoTracking()
            .Where(u => db.StockMovements.Any(m => m.UserId == u.Id))
            .OrderBy(u => u.FullName)
            .Select(u => new Option(u.Id, u.FullName, null))
            .ToListAsync(ct);

    public async Task<IReadOnlyList<MovementRow>> Handle(ExportMovements q, CancellationToken ct) =>
        await Movements(q.Filter, q.Page).Take(Audit.AuditRules.ExportLimit).ToListAsync(ct);

    /// <summary>
    /// The stock journal, joined to names. Products, locations and users deleted (soft) since still show: a movement is
    /// history, it never disappears from the journal because its product was archived.
    /// </summary>
    private IQueryable<MovementRow> Movements(MovementFilter q, PageRequest page)
    {
        var m = db.StockMovements.AsNoTracking();
        var variants = db.Variants.IgnoreQueryFilters([QueryFilters.SoftDelete]);
        var locations = db.Locations.IgnoreQueryFilters([QueryFilters.SoftDelete]);
        if (q.VariantId is { } variantId) m = m.Where(x => x.VariantId == variantId);
        if (q.ProductId is { } productId) m = m.Where(x => variants.Any(v => v.Id == x.VariantId && v.ProductId == productId));
        if (q.Type is { } type) m = m.Where(x => x.Type == type);
        if (q.LotId is { } lotId) m = m.Where(x => x.LotId == lotId);
        if (q.UserId is { } userId) m = m.Where(x => x.UserId == userId);
        if (q.WarehouseId is { } warehouseId)
        {
            m = m.Where(x => locations
                .Any(l => l.WarehouseId == warehouseId && (l.Id == x.FromLocationId || l.Id == x.ToLocationId)));
        }

        if (q.From is { } from) m = m.Where(x => x.OccurredAt >= from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        if (q.To is { } to) m = m.Where(x => x.OccurredAt < to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        if (!string.IsNullOrWhiteSpace(q.Lot))
        {
            var lotLike = new PageRequest(Q: q.Lot).Like!;
            m = m.Where(x => db.Lots.Any(l => l.Id == x.LotId && EF.Functions.ILike(l.LotNumber, lotLike)));
        }

        if (page.Like is { } like)
        {
            m = m.Where(x => (x.SourceDocumentNumber != null && EF.Functions.ILike(x.SourceDocumentNumber, like))
                             || (x.PartnerName != null && EF.Functions.ILike(x.PartnerName, like))
                             || db.Lots.Any(l => l.Id == x.LotId && EF.Functions.ILike(l.LotNumber, like))
                             || variants.Any(vv => vv.Id == x.VariantId && (EF.Functions.ILike(vv.Sku, like) || EF.Functions.ILike(vv.Product!.Name, like))));
        }

        return from x in m
               join v in variants on x.VariantId equals v.Id
               join lot in db.Lots on x.LotId equals lot.Id into lots
               from lot in lots.DefaultIfEmpty()
               join s in db.SerialNumbers on x.SerialNumberId equals s.Id into serials
               from s in serials.DefaultIfEmpty()
               join f in locations on x.FromLocationId equals f.Id into froms
               from f in froms.DefaultIfEmpty()
               join t in locations on x.ToLocationId equals t.Id into tos
               from t in tos.DefaultIfEmpty()
               join u in db.Users on x.UserId equals u.Id into users
               from u in users.DefaultIfEmpty()
               orderby x.OccurredAt descending, x.Id descending
               select new MovementRow(x.Id, x.OccurredAt, x.Type, v.Sku, v.Name == null ? v.Product!.Name : v.Product!.Name + " — " + v.Name,
                   lot != null ? lot.LotNumber : null, s != null ? s.Serial : null,
                   f != null ? f.Warehouse!.Code + "/" + f.Code : null, t != null ? t.Warehouse!.Code + "/" + t.Code : null,
                   x.Quantity, x.UnitCost, x.SourceDocumentType, x.SourceDocumentId, x.SourceDocumentNumber, x.PartnerName, x.Reason, u != null ? u.FullName : null,
                   x.UserId,
                   u != null ? (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where ur.UserId == u.Id orderby r.Name select r.Name).FirstOrDefault() : null,
                   v.ProductId, v.Product!.Unit!.Name,
                   f != null ? f.Warehouse!.Name + " / " + f.Code : null, t != null ? t.Warehouse!.Name + " / " + t.Code : null,
                   lot != null ? lot.ExpiryDate : null);
    }

    public Task<PagedResult<LotRow>> Handle(ListLots q, CancellationToken ct)
    {
        var lots = from lot in db.Lots.AsNoTracking()
                   let onHand = db.StockLevels.Where(l => l.LotId == lot.Id).Sum(l => (decimal?)l.OnHand) ?? 0
                   select new { lot, onHand };
        if (q.VariantId is { } v) lots = lots.Where(x => x.lot.VariantId == v);
        if (q.InStockOnly) lots = lots.Where(x => x.onHand > 0);
        if (q.Page.Like is { } like) lots = lots.Where(x => EF.Functions.ILike(x.lot.LotNumber, like));
        return lots.OrderBy(x => x.lot.ExpiryDate ?? DateOnly.MaxValue)
            .Select(x => new LotRow(x.lot.Id, x.lot.VariantId, x.lot.Variant!.Sku, x.lot.Variant.Product!.Name, x.lot.LotNumber, x.lot.ExpiryDate, x.lot.Status, x.onHand))
            .ToPageAsync(q.Page, ct);
    }

    public async Task<StockAlerts> Handle(GetStockAlerts q, CancellationToken ct)
    {
        var rows = StockRows(null).Where(r => db.Variants.Any(v => v.Id == r.VariantId && v.IsActive && v.Product!.IsActive));
        var outOfStock = await ToRows(rows.Where(r => r.State == StockState.Out && r.MinStock > 0).OrderBy(r => r.Name).Take(100)).ToListAsync(ct);
        var low = await ToRows(rows.Where(r => r.State == StockState.Low).OrderBy(r => r.Available - r.MinStock).Take(100)).ToListAsync(ct);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var limit = today.AddDays(q.ExpiryDays);
        var expiring = await (from lot in db.Lots.AsNoTracking()
                              let onHand = db.StockLevels.Where(l => l.LotId == lot.Id).Sum(l => (decimal?)l.OnHand) ?? 0
                              where lot.ExpiryDate != null && lot.ExpiryDate <= limit && onHand > 0
                              orderby lot.ExpiryDate
                              select new { lot.Id, lot.Variant!.Sku, Name = lot.Variant.Product!.Name, lot.LotNumber, Expiry = lot.ExpiryDate!.Value, onHand })
            .Take(200).ToListAsync(ct);
        return new StockAlerts(outOfStock, low,
            expiring.Select(e => new ExpiryAlert(e.Id, e.Sku, e.Name, e.LotNumber, e.Expiry, e.Expiry.DayNumber - today.DayNumber, e.onHand)).ToList());
    }

    public async Task<StockValuation> Handle(GetStockValuation q, CancellationToken ct)
    {
        var rows = StockRows(q.WarehouseId).Where(r => r.OnHand > 0);
        return new StockValuation(await rows.SumAsync(r => (decimal?)r.Value, ct) ?? 0, await rows.CountAsync(ct));
    }
}
