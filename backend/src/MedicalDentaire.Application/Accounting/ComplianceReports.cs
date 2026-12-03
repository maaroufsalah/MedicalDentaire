using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Application.Partners;
using MedicalDentaire.Domain.Accounting;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Accounting;

// ---- État du droit de timbre ----

public sealed record StampDutyRow(Guid PaymentId, string Number, DateOnly Date, string CustomerCode, string CustomerName, string Invoices, decimal Amount, decimal StampDuty, bool ChargedToCustomer);

public sealed record StampDutyReport(int Year, int Month, PagedResult<StampDutyRow> Rows, int Count, decimal TotalAmount, decimal TotalStampDuty);

public sealed record GetStampDutyReport(int Year, int Month, PageRequest Page) : IQuery<StampDutyReport>;

public sealed record ExportStampDutyReport(int Year, int Month) : IQuery<DocumentFile>;

// ---- Balance âgée ----

public sealed record AgedBalanceRow(Guid PartnerId, string Code, string Name, string? Ice, decimal NotDue, IReadOnlyList<decimal> Buckets, decimal Total, int Documents);

public sealed record AgedBalanceDocument(Guid PartnerId, string Number, string? PartnerReference, DateOnly Date, DateOnly DueDate, decimal TotalTtc, decimal Balance, int DaysOverdue, int Bucket);

public sealed record AgedBalance(PartnerKind Kind, DateOnly AsOf, IReadOnlyList<int> BucketBounds, PagedResult<AgedBalanceRow> Rows, decimal NotDue, IReadOnlyList<decimal> Buckets, decimal Total);

public sealed record GetAgedBalance(PartnerKind Kind, DateOnly? AsOf, PageRequest Page) : IQuery<AgedBalance>;

public sealed record ExportAgedBalance(PartnerKind Kind, DateOnly? AsOf) : IQuery<DocumentFile>;

// ---- État trimestriel des retards de paiement (loi 69-21) ----

public enum LatePaymentStatus { PaidLate, Unpaid }

public sealed record LatePaymentRow(Guid SupplierInvoiceId, string SupplierName, string? SupplierIce, string? SupplierIf, string InvoiceNumber, string InternalNumber,
    DateOnly InvoiceDate, DateOnly DueDate, IReadOnlyList<DateOnly> PaymentDates, int DaysLate, decimal AmountPaidLate, decimal AmountUnpaid, decimal Fine, LatePaymentStatus Status);

public sealed record LatePaymentsReport(int Year, int Quarter, DateOnly From, DateOnly To, PagedResult<LatePaymentRow> Rows, decimal TotalPaidLate, decimal TotalUnpaid, decimal TotalFine,
    decimal FineFirstMonthRate, decimal FineNextMonthRate);

public sealed record GetLatePayments(int Year, int Quarter, PageRequest Page) : IQuery<LatePaymentsReport>;

public sealed record ExportLatePayments(int Year, int Quarter) : IQuery<DocumentFile>;

internal sealed class ComplianceReportHandlers(IAppDbContext db, IReportSpreadsheet spreadsheet)
    : IQueryHandler<GetStampDutyReport, StampDutyReport>, IQueryHandler<ExportStampDutyReport, DocumentFile>,
        IQueryHandler<GetAgedBalance, AgedBalance>, IQueryHandler<ExportAgedBalance, DocumentFile>,
        IQueryHandler<GetLatePayments, LatePaymentsReport>, IQueryHandler<ExportLatePayments, DocumentFile>
{
    // ---------------- Stamp duty ----------------

    private async Task<List<StampDutyRow>> StampDutyRowsAsync(int year, int month, CancellationToken ct)
    {
        var (from, to) = Periods.Month(year, month);
        var payments = await (from p in db.Payments.AsNoTracking()
                              where p.Status == PaymentStatus.Validated && p.StampDuty > 0 && p.PaymentDate >= @from && p.PaymentDate <= to
                              join c in db.Customers.IgnoreQueryFilters([QueryFilters.SoftDelete]) on p.CustomerId equals c.Id
                              orderby p.PaymentDate, p.Number
                              select new { p.Id, p.Number, p.PaymentDate, c.Code, c.Name, p.Amount, p.StampDuty, p.StampDutyChargedToCustomer }).ToListAsync(ct);
        var ids = payments.Select(p => p.Id).ToList();
        var invoices = (await (from a in db.PaymentAllocations.AsNoTracking()
                               where ids.Contains(a.PaymentId) && a.InvoiceId != null
                               join i in db.Invoices on a.InvoiceId equals i.Id
                               select new { a.PaymentId, i.Number }).ToListAsync(ct))
            .GroupBy(x => x.PaymentId).ToDictionary(g => g.Key, g => string.Join(", ", g.Select(x => x.Number).Distinct()));
        return payments.Select(p => new StampDutyRow(p.Id, p.Number, p.PaymentDate, p.Code, p.Name, invoices.GetValueOrDefault(p.Id) ?? "", p.Amount, p.StampDuty, p.StampDutyChargedToCustomer)).ToList();
    }

    public async Task<StampDutyReport> Handle(GetStampDutyReport q, CancellationToken ct)
    {
        var rows = await StampDutyRowsAsync(q.Year, q.Month, ct);
        var filtered = rows.Where(r => ReportFormat.Matches(q.Page, r.Number, r.CustomerName, r.CustomerCode, r.Invoices)).ToList();
        return new StampDutyReport(q.Year, q.Month, ReportFormat.Page(filtered, q.Page), rows.Count, rows.Sum(r => r.Amount), rows.Sum(r => r.StampDuty));
    }

    public async Task<DocumentFile> Handle(ExportStampDutyReport q, CancellationToken ct)
    {
        var rows = await StampDutyRowsAsync(q.Year, q.Month, ct);
        var (from, to) = Periods.Month(q.Year, q.Month);
        var sheet = new ReportSheet("Droit de timbre", "État du droit de timbre", [$"Période du {ReportFormat.Date(from)} au {ReportFormat.Date(to)}"],
            [
                new("Date", ReportColumnKind.Date), new("N° encaissement"), new("Code client"), new("Client"), new("Factures"),
                new("Montant encaissé", ReportColumnKind.Money), new("Droit de timbre", ReportColumnKind.Money), new("À la charge de"),
            ],
            rows.Select(r => new object?[] { r.Date, r.Number, r.CustomerCode, r.CustomerName, r.Invoices, r.Amount, r.StampDuty, r.ChargedToCustomer ? "Client" : "Société" }).ToList(),
            ["Total", null, null, null, $"{rows.Count} encaissement(s)", rows.Sum(r => r.Amount), rows.Sum(r => r.StampDuty), null]);
        return new DocumentFile(spreadsheet.Write([sheet]), $"droit-de-timbre-{q.Year}-{q.Month:00}.xlsx");
    }

    // ---------------- Aged balance ----------------

    private sealed record OpenItem(Guid Id, Guid PartnerId, string Number, string? Reference, DateOnly Date, DateOnly? DueDate, decimal TotalTtc);

    /// <summary>
    /// Balance of each posted invoice as of the date: TTC − validated payments dated on or before it − credit allocations dated on or
    /// before it. Days overdue = as-of − due date (document date when none); ≤ 0 is "non échu", then the first bucket whose bound is ≥ days.
    /// </summary>
    private async Task<(List<AgedBalanceRow> Rows, List<AgedBalanceDocument> Documents, List<int> Bounds)> AgedAsync(PartnerKind kind, DateOnly asOf, CancellationToken ct)
    {
        var settings = await AccountingSettingsLoader.LoadAsync(db, ct);
        var bounds = settings.AgingBuckets.Order().ToList();
        List<OpenItem> items;
        Dictionary<Guid, decimal> settled;
        Dictionary<Guid, PartnerInfo> partners;
        var data = new AccountingData(db);
        if (kind == PartnerKind.Customer)
        {
            items = await db.Invoices.AsNoTracking().Where(i => i.Status != InvoiceStatus.Draft && i.Status != InvoiceStatus.Cancelled && i.DocumentDate <= asOf)
                .Select(i => new OpenItem(i.Id, i.CustomerId, i.Number, null, i.DocumentDate, i.DueDate, i.TotalTtc)).ToListAsync(ct);
            var paid = await (from a in db.PaymentAllocations.AsNoTracking()
                              join p in db.Payments on a.PaymentId equals p.Id
                              where a.InvoiceId != null && p.Status == PaymentStatus.Validated && p.PaymentDate <= asOf
                              select new { Id = a.InvoiceId!.Value, a.Amount }).ToListAsync(ct);
            var credited = await db.CreditNoteAllocations.AsNoTracking().Where(a => a.AllocationDate <= asOf).Select(a => new { Id = a.InvoiceId, a.Amount }).ToListAsync(ct);
            settled = paid.Concat(credited).GroupBy(x => x.Id).ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));
            partners = await data.CustomersAsync(ct);
        }
        else
        {
            items = await db.SupplierInvoices.AsNoTracking().Where(i => i.Status != SupplierInvoiceStatus.Draft && i.Status != SupplierInvoiceStatus.Cancelled && i.DocumentDate <= asOf)
                .Select(i => new OpenItem(i.Id, i.SupplierId, i.Number, i.SupplierReference, i.DocumentDate, i.DueDate, i.TotalTtc)).ToListAsync(ct);
            var paid = await (from a in db.PaymentAllocations.AsNoTracking()
                              join p in db.Payments on a.PaymentId equals p.Id
                              where a.SupplierInvoiceId != null && p.Status == PaymentStatus.Validated && p.PaymentDate <= asOf
                              select new { Id = a.SupplierInvoiceId!.Value, a.Amount }).ToListAsync(ct);
            var credited = await db.SupplierCreditAllocations.AsNoTracking().Where(a => a.AllocationDate <= asOf).Select(a => new { Id = a.SupplierInvoiceId, a.Amount }).ToListAsync(ct);
            settled = paid.Concat(credited).GroupBy(x => x.Id).ToDictionary(g => g.Key, g => g.Sum(x => x.Amount));
            partners = await data.SuppliersAsync(ct);
        }

        var documents = new List<AgedBalanceDocument>();
        foreach (var i in items)
        {
            var balance = i.TotalTtc - settled.GetValueOrDefault(i.Id);
            if (balance <= 0) continue;
            var due = i.DueDate ?? i.Date;
            var days = asOf.DayNumber - due.DayNumber;
            documents.Add(new AgedBalanceDocument(i.PartnerId, i.Number, i.Reference, i.Date, due, i.TotalTtc, balance, days, AgingBucket(days, bounds)));
        }

        var rows = documents.GroupBy(d => d.PartnerId).Select(g =>
        {
            var p = partners[g.Key];
            var buckets = Enumerable.Range(1, bounds.Count + 1).Select(b => g.Where(d => d.Bucket == b).Sum(d => d.Balance)).ToList();
            return new AgedBalanceRow(p.Id, p.Code, p.Name, p.Ice, g.Where(d => d.Bucket == 0).Sum(d => d.Balance), buckets, g.Sum(d => d.Balance), g.Count());
        }).OrderByDescending(r => r.Total).ThenBy(r => r.Name).ToList();
        return (rows, documents.OrderBy(d => partners[d.PartnerId].Name).ThenBy(d => d.DueDate).ToList(), bounds);
    }

    /// <summary>0 = not due (days ≤ 0); 1..n = first bound ≥ days; n + 1 = beyond the last bound.</summary>
    internal static int AgingBucket(int daysOverdue, IReadOnlyList<int> bounds)
    {
        if (daysOverdue <= 0) return 0;
        for (var b = 0; b < bounds.Count; b++) if (daysOverdue <= bounds[b]) return b + 1;
        return bounds.Count + 1;
    }

    public async Task<AgedBalance> Handle(GetAgedBalance q, CancellationToken ct)
    {
        var asOf = q.AsOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var (rows, _, bounds) = await AgedAsync(q.Kind, asOf, ct);
        var filtered = rows.Where(r => ReportFormat.Matches(q.Page, r.Code, r.Name, r.Ice)).ToList();
        filtered = (q.Page.SortBy, q.Page.Descending) switch
        {
            ("name", false) => filtered.OrderBy(r => r.Name).ToList(),
            ("name", true) => filtered.OrderByDescending(r => r.Name).ToList(),
            ("total", false) => filtered.OrderBy(r => r.Total).ToList(),
            _ => filtered,
        };
        return new AgedBalance(q.Kind, asOf, bounds, ReportFormat.Page(filtered, q.Page), rows.Sum(r => r.NotDue),
            Enumerable.Range(0, bounds.Count + 1).Select(b => rows.Sum(r => r.Buckets[b])).ToList(), rows.Sum(r => r.Total));
    }

    internal static IReadOnlyList<string> BucketLabels(IReadOnlyList<int> bounds)
    {
        var labels = new List<string> { "Non échu" };
        for (var b = 0; b < bounds.Count; b++) labels.Add($"{(b == 0 ? 1 : bounds[b - 1] + 1)}–{bounds[b]} j");
        labels.Add($"> {bounds[^1]} j");
        return labels;
    }

    public async Task<DocumentFile> Handle(ExportAgedBalance q, CancellationToken ct)
    {
        var asOf = q.AsOf ?? DateOnly.FromDateTime(DateTime.UtcNow);
        var (rows, documents, bounds) = await AgedAsync(q.Kind, asOf, ct);
        var labels = BucketLabels(bounds);
        var customer = q.Kind == PartnerKind.Customer;
        var subtitle = new[] { $"Au {ReportFormat.Date(asOf)}" };
        var summary = new ReportSheet("Synthèse", customer ? "Balance âgée clients" : "Balance âgée fournisseurs", subtitle,
            [new("Code"), new(customer ? "Client" : "Fournisseur"), new("ICE"), .. labels.Select(l => new ReportColumn(l, ReportColumnKind.Money)), new("Total", ReportColumnKind.Money)],
            rows.Select(r => (object?[])[r.Code, r.Name, r.Ice, r.NotDue, .. r.Buckets.Cast<object?>(), r.Total]).ToList(),
            ["Total", null, null, rows.Sum(r => r.NotDue), .. Enumerable.Range(0, bounds.Count + 1).Select(b => (object?)rows.Sum(r => r.Buckets[b])), rows.Sum(r => r.Total)]);
        var names = rows.ToDictionary(r => r.PartnerId, r => r.Name);
        var detail = new ReportSheet("Détail", customer ? "Factures client ouvertes" : "Factures fournisseur ouvertes", subtitle,
            [
                new(customer ? "Client" : "Fournisseur"), new("N° facture"), new("Réf. fournisseur"), new("Date", ReportColumnKind.Date), new("Échéance", ReportColumnKind.Date),
                new("TTC", ReportColumnKind.Money), new("Solde", ReportColumnKind.Money), new("Jours de retard", ReportColumnKind.Integer), new("Tranche"),
            ],
            documents.Select(d => new object?[] { names[d.PartnerId], d.Number, d.PartnerReference, d.Date, d.DueDate, d.TotalTtc, d.Balance, Math.Max(0, d.DaysOverdue), labels[d.Bucket] }).ToList(),
            ["Total", null, null, null, null, null, documents.Sum(d => d.Balance), null, null]);
        return new DocumentFile(spreadsheet.Write([summary, detail]), $"balance-agee-{(customer ? "clients" : "fournisseurs")}-{asOf:yyyy-MM-dd}.xlsx");
    }

    // ---------------- Late payments (69-21) ----------------

    /// <summary>
    /// Supplier invoices of the quarter's late-payment statement: for each invoice, the validated payments dated in the quarter after
    /// the due date (days late = payment date − due date, the largest is shown), and the part still unpaid at the end of the quarter
    /// when the due date is passed (days late = quarter end − due date). Fine (informative) per paid-late payment and on the unpaid part.
    /// </summary>
    private async Task<(List<LatePaymentRow> Rows, AccountingSettings Settings, DateOnly From, DateOnly To)> LateAsync(int year, int quarter, CancellationToken ct)
    {
        var (from, to) = Periods.Quarter(year, quarter);
        var settings = await AccountingSettingsLoader.LoadAsync(db, ct);
        var invoices = await db.SupplierInvoices.AsNoTracking()
            .Where(i => i.Status != SupplierInvoiceStatus.Draft && i.Status != SupplierInvoiceStatus.Cancelled && i.DocumentDate <= to)
            .Select(i => new { i.Id, i.SupplierId, i.Number, i.SupplierReference, i.DocumentDate, Due = i.DueDate ?? i.DocumentDate, i.TotalTtc }).ToListAsync(ct);
        var payments = await (from a in db.PaymentAllocations.AsNoTracking()
                              join p in db.Payments on a.PaymentId equals p.Id
                              where a.SupplierInvoiceId != null && p.Status == PaymentStatus.Validated && p.PaymentDate <= to
                              select new { Id = a.SupplierInvoiceId!.Value, p.PaymentDate, a.Amount }).ToListAsync(ct);
        var credits = await db.SupplierCreditAllocations.AsNoTracking().Where(a => a.AllocationDate <= to).Select(a => new { Id = a.SupplierInvoiceId, a.Amount }).ToListAsync(ct);
        var paymentsBy = payments.ToLookup(p => p.Id);
        var creditsBy = credits.GroupBy(c => c.Id).ToDictionary(g => g.Key, g => g.Sum(c => c.Amount));
        var suppliers = await new AccountingData(db).SuppliersAsync(ct);

        var rows = new List<LatePaymentRow>();
        foreach (var i in invoices)
        {
            var late = paymentsBy[i.Id].Where(p => p.PaymentDate >= from && p.PaymentDate > i.Due).OrderBy(p => p.PaymentDate).ToList();
            var unpaid = i.TotalTtc - paymentsBy[i.Id].Sum(p => p.Amount) - creditsBy.GetValueOrDefault(i.Id);
            var unpaidLate = unpaid > 0 && i.Due < to ? unpaid : 0;
            if (late.Count == 0 && unpaidLate == 0) continue;
            var lateDays = late.Select(p => p.PaymentDate.DayNumber - i.Due.DayNumber).DefaultIfEmpty(0).Max();
            var unpaidDays = unpaidLate > 0 ? to.DayNumber - i.Due.DayNumber : 0;
            var fine = late.Sum(p => LatePaymentFine.Compute(p.Amount, p.PaymentDate.DayNumber - i.Due.DayNumber, settings.LateFineFirstMonthRate, settings.LateFineNextMonthRate))
                       + LatePaymentFine.Compute(unpaidLate, unpaidDays, settings.LateFineFirstMonthRate, settings.LateFineNextMonthRate);
            var s = suppliers[i.SupplierId];
            rows.Add(new LatePaymentRow(i.Id, s.Name, s.Ice, s.IdentifiantFiscal, i.SupplierReference ?? i.Number, i.Number, i.DocumentDate, i.Due,
                late.Select(p => p.PaymentDate).Distinct().ToList(), Math.Max(lateDays, unpaidDays), late.Sum(p => p.Amount), unpaidLate, fine,
                unpaidLate > 0 ? LatePaymentStatus.Unpaid : LatePaymentStatus.PaidLate));
        }

        return (rows.OrderBy(r => r.SupplierName).ThenBy(r => r.DueDate).ToList(), settings, from, to);
    }

    public async Task<LatePaymentsReport> Handle(GetLatePayments q, CancellationToken ct)
    {
        var (rows, settings, from, to) = await LateAsync(q.Year, q.Quarter, ct);
        var filtered = rows.Where(r => ReportFormat.Matches(q.Page, r.SupplierName, r.SupplierIce, r.InvoiceNumber, r.InternalNumber)).ToList();
        return new LatePaymentsReport(q.Year, q.Quarter, from, to, ReportFormat.Page(filtered, q.Page), rows.Sum(r => r.AmountPaidLate), rows.Sum(r => r.AmountUnpaid),
            rows.Sum(r => r.Fine), settings.LateFineFirstMonthRate, settings.LateFineNextMonthRate);
    }

    public async Task<DocumentFile> Handle(ExportLatePayments q, CancellationToken ct)
    {
        var (rows, settings, from, to) = await LateAsync(q.Year, q.Quarter, ct);
        var sheet = new ReportSheet("Retards", $"État des délais de paiement — T{q.Quarter} {q.Year}",
            [
                $"Période du {ReportFormat.Date(from)} au {ReportFormat.Date(to)}",
                $"Amende indicative : {settings.LateFineFirstMonthRate:0.##} % le premier mois, {settings.LateFineNextMonthRate:0.##} % par mois suivant (à valider par le comptable)",
            ],
            [
                new("Fournisseur"), new("ICE"), new("IF"), new("N° facture"), new("N° interne"), new("Date facture", ReportColumnKind.Date), new("Échéance", ReportColumnKind.Date),
                new("Date(s) de paiement"), new("Jours de retard", ReportColumnKind.Integer), new("Montant payé en retard", ReportColumnKind.Money),
                new("Montant non payé", ReportColumnKind.Money), new("Amende indicative", ReportColumnKind.Money), new("Situation"),
            ],
            rows.Select(r => new object?[]
            {
                r.SupplierName, r.SupplierIce, r.SupplierIf, r.InvoiceNumber, r.InternalNumber, r.InvoiceDate, r.DueDate, string.Join(", ", r.PaymentDates.Select(ReportFormat.Date)),
                r.DaysLate, r.AmountPaidLate, r.AmountUnpaid, r.Fine, r.Status == LatePaymentStatus.Unpaid ? "Non payée à la fin du trimestre" : "Payée en retard",
            }).ToList(),
            ["Total", null, null, null, null, null, null, null, null, rows.Sum(r => r.AmountPaidLate), rows.Sum(r => r.AmountUnpaid), rows.Sum(r => r.Fine), null]);
        return new DocumentFile(spreadsheet.Write([sheet]), $"retards-paiement-{q.Year}-T{q.Quarter}.xlsx");
    }
}
