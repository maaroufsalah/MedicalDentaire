using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Security;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Dashboard;

/// <summary>Current period value and the same-to-date value of the previous period.</summary>
public sealed record Comparison(decimal Current, decimal Previous);

public sealed record ChannelRevenue(SalesChannel Channel, decimal Amount);
public sealed record DailyRevenue(DateOnly Date, decimal Amount);
public sealed record TopProduct(Guid VariantId, string Sku, string Name, decimal Quantity, decimal Revenue);

public sealed record SalesSection(Comparison Today, Comparison Month, Comparison Year, IReadOnlyList<ChannelRevenue> Channels, IReadOnlyList<DailyRevenue> Daily,
    IReadOnlyList<TopProduct> TopProducts);

public sealed record MarginLine(decimal Revenue, decimal Cost, decimal Margin, decimal? Rate);
public sealed record MarginSection(MarginLine Month, MarginLine Year);

public sealed record StockAlertRow(Guid VariantId, string Sku, string Name, decimal Available, decimal MinStock, bool OutOfStock);
public sealed record ExpiringLot(Guid LotId, string Sku, string Name, string LotNumber, DateOnly ExpiryDate, int DaysLeft, decimal OnHand);

/// <remarks><c>StockValue</c> is null when the user cannot see the valuation.</remarks>
public sealed record StockSection(int OutOfStock, int LowStock, IReadOnlyList<StockAlertRow> Alerts, int Expiring30, int Expiring60, int Expiring90,
    IReadOnlyList<ExpiringLot> Expiring, decimal? StockValue);

public sealed record BalanceSummary(decimal Open, decimal Overdue, int OpenCount, int OverdueCount);
public sealed record FinanceSection(BalanceSummary Receivables, BalanceSummary Payables);

public sealed record PendingReceipt(Guid Id, string Number, string SupplierName, DateOnly DocumentDate, DateOnly? ExpectedDate, PurchaseOrderStatus Status, decimal TotalTtc);
public sealed record PurchasingSection(int PendingCount, IReadOnlyList<PendingReceipt> Pending);

public sealed record OpenSessionRow(Guid Id, string Number, string RegisterName, string OpenedByName, DateTime OpenedAt, decimal ExpectedAmount);
public sealed record CashSection(IReadOnlyList<OpenSessionRow> OpenSessions);

/// <summary>Shipments planned today (and delivered among them), late (still open after their date), failed (awaiting a decision), COD collected and not remitted.</summary>
public sealed record DeliveriesSection(int Today, int DeliveredToday, int Late, int Failed, decimal CodToRemit, int CodToRemitCount);

/// <summary>Each section is null when the user lacks the matching view permission.</summary>
public sealed record DashboardDto(DateOnly Today, SalesSection? Sales, MarginSection? Margin, StockSection? Stock, FinanceSection? Finance,
    PurchasingSection? Purchasing, CashSection? Cash, DeliveriesSection? Deliveries = null);

public sealed record GetDashboard : IQuery<DashboardDto>;

/// <summary>
/// Home dashboard. Every figure is aggregated by PostgreSQL (GROUP BY / SUM / COUNT); only small
/// aggregate rows and top-10 lists come back. Sections follow the user's view permissions so the
/// endpoint never reveals data the module screens would refuse.
/// </summary>
internal sealed class DashboardHandler(IAppDbContext db, ICurrentUser user) : IQueryHandler<GetDashboard, DashboardDto>
{
    private const int TopCount = 10;

    private static readonly InvoiceStatus[] IssuedInvoice = [InvoiceStatus.Issued, InvoiceStatus.PartiallyPaid, InvoiceStatus.Paid];

    public async Task<DashboardDto> Handle(GetDashboard q, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var canSales = user.Can(Permissions.Sales.View);
        var canValuation = user.Can(Permissions.Stock.ViewValuation);

        // Sequential awaits: one DbContext does not run queries in parallel.
        var sales = canSales ? await SalesAsync(today, ct) : null;
        var margin = canSales && canValuation ? await MarginAsync(today, ct) : null;
        var stock = user.Can(Permissions.Stock.View) ? await StockAsync(today, canValuation, ct) : null;
        var finance = user.Can(Permissions.Payments.View) ? await FinanceAsync(today, ct) : null;
        var purchasing = user.Can(Permissions.Purchasing.View) ? await PurchasingAsync(ct) : null;
        var cash = user.Can(Permissions.Cash.View) ? await CashAsync(ct) : null;
        var deliveries = user.Can(Permissions.Deliveries.View) ? await DeliveriesAsync(today, ct) : null;
        return new DashboardDto(today, sales, margin, stock, finance, purchasing, cash, deliveries);
    }

    private static DateOnly MonthStart(DateOnly d) => new(d.Year, d.Month, 1);
    private static DateOnly YearStart(DateOnly d) => new(d.Year, 1, 1);

    /// <summary>Same day one month earlier, clamped to the last day of that month (31 March → 28/29 February).</summary>
    private static DateOnly SameDayPreviousMonth(DateOnly d) => d.AddMonths(-1);

    /// <summary>Net revenue HT per business date: issued invoices minus issued credit notes.</summary>
    private async Task<Dictionary<DateOnly, decimal>> NetRevenueByDayAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var invoices = await db.Invoices.AsNoTracking()
            .Where(i => IssuedInvoice.Contains(i.Status) && i.DocumentDate >= from && i.DocumentDate <= to)
            .GroupBy(i => i.DocumentDate).Select(g => new { Date = g.Key, Amount = g.Sum(i => i.TotalHt) }).ToListAsync(ct);
        var credits = await db.CreditNotes.AsNoTracking()
            .Where(c => c.Status == CreditNoteStatus.Issued && c.DocumentDate >= from && c.DocumentDate <= to)
            .GroupBy(c => c.DocumentDate).Select(g => new { Date = g.Key, Amount = g.Sum(c => c.TotalHt) }).ToListAsync(ct);

        var byDay = invoices.ToDictionary(x => x.Date, x => x.Amount);
        foreach (var c in credits) byDay[c.Date] = byDay.GetValueOrDefault(c.Date) - c.Amount;
        return byDay;
    }

    private async Task<SalesSection> SalesAsync(DateOnly today, CancellationToken ct)
    {
        var previousYearStart = YearStart(today).AddYears(-1);
        var daily30Start = today.AddDays(-29);
        var from = daily30Start < previousYearStart ? daily30Start : previousYearStart;
        var byDay = await NetRevenueByDayAsync(from, today, ct);
        decimal Sum(DateOnly start, DateOnly end) => byDay.Where(x => x.Key >= start && x.Key <= end).Sum(x => x.Value);

        var monthStart = MonthStart(today);
        var previousMonthEnd = SameDayPreviousMonth(today);
        var todayRevenue = new Comparison(Sum(today, today), Sum(today.AddDays(-1), today.AddDays(-1)));
        var month = new Comparison(Sum(monthStart, today), Sum(MonthStart(previousMonthEnd), previousMonthEnd));
        var year = new Comparison(Sum(YearStart(today), today), Sum(previousYearStart, today.AddYears(-1)));
        var daily = Enumerable.Range(0, 30).Select(i => daily30Start.AddDays(i)).Select(d => new DailyRevenue(d, byDay.GetValueOrDefault(d))).ToList();

        // Invoices without an order (direct invoicing) count as the Direct channel.
        var channelInvoices = await (from i in db.Invoices.AsNoTracking()
                                     where IssuedInvoice.Contains(i.Status) && i.DocumentDate >= monthStart && i.DocumentDate <= today
                                     join o in db.SalesOrders on i.SalesOrderId equals o.Id into os
                                     from o in os.DefaultIfEmpty()
                                     group i.TotalHt by o == null ? SalesChannel.Direct : o.Channel into g
                                     select new { Channel = g.Key, Amount = g.Sum() }).ToListAsync(ct);
        var channelCredits = await (from c in db.CreditNotes.AsNoTracking()
                                    where c.Status == CreditNoteStatus.Issued && c.DocumentDate >= monthStart && c.DocumentDate <= today
                                    join i in db.Invoices on c.InvoiceId equals i.Id
                                    join o in db.SalesOrders on i.SalesOrderId equals o.Id into os
                                    from o in os.DefaultIfEmpty()
                                    group c.TotalHt by o == null ? SalesChannel.Direct : o.Channel into g
                                    select new { Channel = g.Key, Amount = g.Sum() }).ToListAsync(ct);
        var channels = Enum.GetValues<SalesChannel>()
            .Select(ch => new ChannelRevenue(ch, channelInvoices.Where(x => x.Channel == ch).Sum(x => x.Amount) - channelCredits.Where(x => x.Channel == ch).Sum(x => x.Amount)))
            .Where(ch => ch.Channel != SalesChannel.WooCommerce || ch.Amount != 0)
            .ToList();

        // Net of the month's credit notes, like the month revenue above it: a credited line gives back its quantity and amount.
        var sold = await (from l in db.InvoiceLines.AsNoTracking()
                          join i in db.Invoices on l.InvoiceId equals i.Id
                          where IssuedInvoice.Contains(i.Status) && i.DocumentDate >= monthStart && i.DocumentDate <= today
                          group l by l.VariantId into g
                          select new { VariantId = g.Key, Quantity = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.TotalHt) }).ToListAsync(ct);
        var credited = await (from c in db.CreditNotes.AsNoTracking()
                              where c.Status == CreditNoteStatus.Issued && c.DocumentDate >= monthStart && c.DocumentDate <= today
                              from l in c.Lines
                              group l by l.VariantId into g
                              select new { VariantId = g.Key, Quantity = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.TotalHt) }).ToListAsync(ct);
        var top = sold.Concat(credited.Select(x => new { x.VariantId, Quantity = -x.Quantity, Revenue = -x.Revenue }))
            .GroupBy(x => x.VariantId)
            .Select(g => new { VariantId = g.Key, Quantity = g.Sum(x => x.Quantity), Revenue = g.Sum(x => x.Revenue) })
            .Where(x => x.Revenue > 0)
            .OrderByDescending(x => x.Revenue).Take(TopCount).ToList();
        var ids = top.Select(t => t.VariantId).ToList();
        var names = await db.Variants.AsNoTracking().Where(v => ids.Contains(v.Id))
            .Select(v => new { v.Id, v.Sku, Name = v.Name == null ? v.Product!.Name : v.Product!.Name + " — " + v.Name }).ToDictionaryAsync(v => v.Id, ct);
        var topProducts = top.Select(t => new TopProduct(t.VariantId, names.GetValueOrDefault(t.VariantId)?.Sku ?? "", names.GetValueOrDefault(t.VariantId)?.Name ?? "", t.Quantity, t.Revenue)).ToList();

        return new SalesSection(todayRevenue, month, year, channels, daily, topProducts);
    }

    /// <summary>
    /// Gross margin = net revenue HT − cost of goods sold. The cost is the CUMP frozen on each stock-out
    /// movement (delivery, counter sale) at the time it left, minus customer returns put back in stock.
    /// </summary>
    private async Task<MarginSection> MarginAsync(DateOnly today, CancellationToken ct)
    {
        async Task<MarginLine> LineAsync(DateOnly start)
        {
            var byDay = await NetRevenueByDayAsync(start, today, ct);
            var revenue = byDay.Values.Sum();
            var startUtc = start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var endUtc = today.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            var cost = await db.StockMovements.AsNoTracking()
                .Where(m => m.OccurredAt >= startUtc && m.OccurredAt < endUtc
                            && (m.Type == MovementType.Delivery || m.Type == MovementType.PosSale || m.Type == MovementType.CustomerReturn))
                .SumAsync(m => (decimal?)(m.Type == MovementType.CustomerReturn ? -m.Quantity * m.UnitCost : m.Quantity * m.UnitCost), ct) ?? 0;
            cost = Math.Round(cost, 2, MidpointRounding.AwayFromZero);
            var margin = revenue - cost;
            return new MarginLine(revenue, cost, margin, revenue == 0 ? null : Math.Round(margin / revenue * 100, 2, MidpointRounding.AwayFromZero));
        }

        var month = await LineAsync(MonthStart(today));
        var year = await LineAsync(YearStart(today));
        return new MarginSection(month, year);
    }

    private sealed class VariantStock
    {
        public Guid VariantId { get; init; }
        public string Sku { get; init; } = "";
        public string Name { get; init; } = "";
        public decimal OnHand { get; init; }
        public decimal Available { get; init; }
        public decimal MinStock { get; init; }
        public decimal Value { get; init; }
    }

    private async Task<StockSection> StockAsync(DateOnly today, bool withValue, CancellationToken ct)
    {
        var totals = db.StockLevels.AsNoTracking().GroupBy(l => l.VariantId)
            .Select(g => new { VariantId = g.Key, OnHand = g.Sum(x => x.OnHand), Available = g.Sum(x => x.OnHand - x.Reserved) });

        // COALESCE rather than "t == null ? 0 : ..." so the computed columns stay filterable in SQL.
        IQueryable<VariantStock> Rows(bool activeOnly) =>
                   from v in activeOnly ? db.Variants.AsNoTracking().Where(v => v.IsActive && v.Product!.IsActive) : db.Variants.AsNoTracking()
                   join t in totals on v.Id equals t.VariantId into tt
                   from t in tt.DefaultIfEmpty()
                   let onHand = (decimal?)t.OnHand ?? 0
                   let available = (decimal?)t.Available ?? 0
                   select new VariantStock
                   {
                       VariantId = v.Id, Sku = v.Sku, Name = v.Name == null ? v.Product!.Name : v.Product!.Name + " — " + v.Name,
                       OnHand = onHand, Available = available, MinStock = v.MinStock, Value = onHand * v.AverageCost,
                   };

        // Same rules as the stock alerts screen: out = nothing available on a product with a threshold.
        var active = Rows(activeOnly: true);
        var outQuery = active.Where(r => r.Available <= 0 && r.MinStock > 0);
        var lowQuery = active.Where(r => r.Available > 0 && r.Available <= r.MinStock);
        var outCount = await outQuery.CountAsync(ct);
        var lowCount = await lowQuery.CountAsync(ct);
        var alerts = await outQuery.OrderBy(r => r.Name).Take(TopCount)
            .Select(r => new StockAlertRow(r.VariantId, r.Sku, r.Name, r.Available, r.MinStock, true)).ToListAsync(ct);
        if (alerts.Count < TopCount)
        {
            alerts.AddRange(await lowQuery.OrderBy(r => r.Available - r.MinStock).Take(TopCount - alerts.Count)
                .Select(r => new StockAlertRow(r.VariantId, r.Sku, r.Name, r.Available, r.MinStock, false)).ToListAsync(ct));
        }

        decimal? value = withValue ? await Rows(activeOnly: false).Where(r => r.OnHand > 0).SumAsync(r => (decimal?)r.Value, ct) ?? 0 : null;

        var (limit30, limit60, limit90) = (today.AddDays(30), today.AddDays(60), today.AddDays(90));
        var lots = from lot in db.Lots.AsNoTracking()
                   let onHand = db.StockLevels.Where(l => l.LotId == lot.Id).Sum(l => (decimal?)l.OnHand) ?? 0
                   where lot.ExpiryDate != null && lot.ExpiryDate <= limit90 && onHand > 0
                   select new { lot, onHand };
        var buckets = await lots.GroupBy(_ => 1).Select(g => new
        {
            D30 = g.Count(x => x.lot.ExpiryDate <= limit30),
            D60 = g.Count(x => x.lot.ExpiryDate <= limit60),
            D90 = g.Count(),
        }).FirstOrDefaultAsync(ct);
        var expiring = await lots.OrderBy(x => x.lot.ExpiryDate).Take(TopCount)
            .Select(x => new { x.lot.Id, x.lot.Variant!.Sku, Name = x.lot.Variant.Name == null ? x.lot.Variant.Product!.Name : x.lot.Variant.Product!.Name + " — " + x.lot.Variant.Name, x.lot.LotNumber, Expiry = x.lot.ExpiryDate!.Value, x.onHand }).ToListAsync(ct);

        return new StockSection(outCount, lowCount, alerts, buckets?.D30 ?? 0, buckets?.D60 ?? 0, buckets?.D90 ?? 0,
            expiring.Select(e => new ExpiringLot(e.Id, e.Sku, e.Name, e.LotNumber, e.Expiry, e.Expiry.DayNumber - today.DayNumber, e.onHand)).ToList(), value);
    }

    private async Task<FinanceSection> FinanceAsync(DateOnly today, CancellationToken ct)
    {
        var receivables = await db.Invoices.AsNoTracking()
            .Where(i => (i.Status == InvoiceStatus.Issued || i.Status == InvoiceStatus.PartiallyPaid) && i.TotalTtc - i.PaidAmount - i.CreditedAmount > 0)
            .Select(i => new { Balance = i.TotalTtc - i.PaidAmount - i.CreditedAmount, Overdue = i.DueDate != null && i.DueDate < today })
            .GroupBy(_ => 1)
            .Select(g => new BalanceSummary(g.Sum(x => x.Balance), g.Sum(x => x.Overdue ? x.Balance : 0), g.Count(), g.Count(x => x.Overdue)))
            .FirstOrDefaultAsync(ct);
        var payables = await db.SupplierInvoices.AsNoTracking()
            .Where(i => (i.Status == SupplierInvoiceStatus.Validated || i.Status == SupplierInvoiceStatus.PartiallyPaid) && i.TotalTtc - i.PaidAmount - i.CreditedAmount > 0)
            .Select(i => new { Balance = i.TotalTtc - i.PaidAmount - i.CreditedAmount, Overdue = i.DueDate != null && i.DueDate < today })
            .GroupBy(_ => 1)
            .Select(g => new BalanceSummary(g.Sum(x => x.Balance), g.Sum(x => x.Overdue ? x.Balance : 0), g.Count(), g.Count(x => x.Overdue)))
            .FirstOrDefaultAsync(ct);
        var empty = new BalanceSummary(0, 0, 0, 0);
        return new FinanceSection(receivables ?? empty, payables ?? empty);
    }

    private async Task<PurchasingSection> PurchasingAsync(CancellationToken ct)
    {
        var pending = db.PurchaseOrders.AsNoTracking().Where(o => o.Status == PurchaseOrderStatus.Confirmed || o.Status == PurchaseOrderStatus.PartiallyReceived);
        var count = await pending.CountAsync(ct);
        var list = await pending.OrderBy(o => o.ExpectedDate ?? DateOnly.MaxValue).ThenBy(o => o.DocumentDate).Take(TopCount)
            .Select(o => new PendingReceipt(o.Id, o.Number, o.Supplier!.Name, o.DocumentDate, o.ExpectedDate, o.Status, o.TotalTtc)).ToListAsync(ct);
        return new PurchasingSection(count, list);
    }

    private async Task<CashSection> CashAsync(CancellationToken ct)
    {
        var sessions = await (from s in db.CashSessions.AsNoTracking()
                              where s.Status == CashSessionStatus.Open
                              join u in db.Users on s.OpenedBy equals u.Id
                              orderby s.OpenedAt
                              select new OpenSessionRow(s.Id, s.Number, s.CashRegister!.Name, u.FullName, s.OpenedAt, s.OpeningFloat + s.Movements.Sum(m => m.Amount)))
            .ToListAsync(ct);
        return new CashSection(sessions);
    }

    private async Task<DeliveriesSection> DeliveriesAsync(DateOnly today, CancellationToken ct)
    {
        var open = Deliveries.ShipmentHandlers.Open;
        var counts = await db.Shipments.AsNoTracking().Where(s => s.Status != Domain.Deliveries.ShipmentStatus.Cancelled)
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Today = g.Count(s => s.ScheduledDate == today),
                Delivered = g.Count(s => s.ScheduledDate == today && s.Status == Domain.Deliveries.ShipmentStatus.Delivered),
                Late = g.Count(s => open.Contains(s.Status) && s.ScheduledDate < today),
                Failed = g.Count(s => s.Status == Domain.Deliveries.ShipmentStatus.Failed),
            }).FirstOrDefaultAsync(ct);
        var cod = await db.Shipments.AsNoTracking().Where(Deliveries.ShipmentHandlers.CodPendingFilter(db))
            .GroupBy(_ => 1).Select(g => new { Count = g.Count(), Amount = g.Sum(s => s.CollectedAmount ?? 0) }).FirstOrDefaultAsync(ct);
        return new DeliveriesSection(counts?.Today ?? 0, counts?.Delivered ?? 0, counts?.Late ?? 0, counts?.Failed ?? 0, cod?.Amount ?? 0, cod?.Count ?? 0);
    }
}
