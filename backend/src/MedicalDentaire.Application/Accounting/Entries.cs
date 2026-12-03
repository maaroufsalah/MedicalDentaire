using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain;
using MedicalDentaire.Domain.Deliveries;
using MedicalDentaire.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Accounting;

/// <summary>Journals of the export: sales, purchases, cash (espèces), bank (other means of payment) and miscellaneous.</summary>
public enum JournalKind { Sales, Purchases, Cash, Bank, Misc }

public enum EntrySource { Invoice, CreditNote, SupplierInvoice, SupplierCreditNote, PriceVariance, Payment, CashMovement, CodRemittance }

/// <summary>One accounting entry line (écriture). Lines of the same <see cref="Piece"/> balance (Σ debit = Σ credit).</summary>
public sealed record EntryLine(DateOnly Date, JournalKind Journal, string JournalCode, string Piece, string Account, string? Auxiliary, string? PartnerName,
    string Label, decimal Debit, decimal Credit, EntrySource Source, Guid SourceId);

public sealed record JournalTotal(JournalKind Journal, string Code, decimal Debit, decimal Credit, int Lines);

public sealed record JournalEntries(DateOnly From, DateOnly To, JournalKind? Journal, PagedResult<EntryLine> Lines, decimal TotalDebit, decimal TotalCredit, IReadOnlyList<JournalTotal> Journals);

public sealed record GetJournalEntries(JournalKind? Journal, DateOnly From, DateOnly To, PageRequest Page) : IQuery<JournalEntries>;

public enum EntryExportFormat { Csv, Xlsx }

public sealed record ExportEntries(JournalKind? Journal, DateOnly From, DateOnly To, EntryExportFormat Format) : IQuery<DocumentFile>;

/// <summary>
/// Builds the accounting entries (CGNC) of a period from the posted documents (D75). Accounts and journal codes come from the account mapping
/// settings. Every piece is checked to balance before anything is shown or exported.
/// </summary>
internal sealed class EntryGenerator(IAppDbContext db)
{
    private IReadOnlyDictionary<string, string> _map = new Dictionary<string, string>();
    private readonly List<EntryLine> _lines = [];

    public async Task<List<EntryLine>> GenerateAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        Periods.Ensure(from, to);
        _map = await AccountCatalog.LoadAsync(db, ct);
        var data = new AccountingData(db);

        foreach (var d in await data.InvoicesAsync(from, to, null, ct)) Sale(d, credit: false);
        foreach (var d in await data.CreditNotesAsync(from, to, null, ct)) Sale(d, credit: true);
        foreach (var d in await data.SupplierInvoicesAsync(from, to, null, ct)) Purchase(d, credit: false);
        foreach (var d in await data.SupplierCreditNotesAsync(from, to, ct)) Purchase(d, credit: true);
        await PriceVariancesAsync(from, to, ct);
        await PaymentsAsync(from, to, await data.CustomersAsync(ct), await data.SuppliersAsync(ct), ct);
        await CashMovementsAsync(from, to, ct);
        await RemittancesAsync(from, to, ct);

        EnsureBalanced(_lines);
        return _lines.OrderBy(l => l.Date).ThenBy(l => l.Journal).ThenBy(l => l.Piece, StringComparer.Ordinal).ToList();
    }

    /// <summary>Σ debit = Σ credit for every piece of every journal, else the export is refused (ENTRIES_UNBALANCED).</summary>
    internal static void EnsureBalanced(IEnumerable<EntryLine> lines)
    {
        foreach (var piece in lines.GroupBy(l => (l.Journal, l.Piece)))
        {
            var debit = piece.Sum(l => l.Debit);
            var credit = piece.Sum(l => l.Credit);
            if (debit != credit)
            {
                throw new DomainException("ENTRIES_UNBALANCED", $"Piece {piece.Key.Piece} is not balanced (debit {debit:0.00}, credit {credit:0.00}).",
                    new Dictionary<string, object?> { ["piece"] = piece.Key.Piece, ["debit"] = debit.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), ["credit"] = credit.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) });
            }
        }
    }

    private string A(string key) => AccountCatalog.Get(_map, key);

    private string JournalCode(JournalKind j) => A(j switch
    {
        JournalKind.Sales => AccountCatalog.JournalSales,
        JournalKind.Purchases => AccountCatalog.JournalPurchases,
        JournalKind.Cash => AccountCatalog.JournalCash,
        JournalKind.Bank => AccountCatalog.JournalBank,
        _ => AccountCatalog.JournalMisc,
    });

    /// <summary>Adds a line; a negative amount goes to the other side, zero lines are dropped.</summary>
    private void Add(DateOnly date, JournalKind journal, string piece, string account, PartnerInfo? partner, string label, decimal debit, EntrySource source, Guid sourceId)
    {
        if (debit == 0) return;
        _lines.Add(new EntryLine(date, journal, JournalCode(journal), piece, account, partner?.Code, partner?.Name, label,
            debit > 0 ? debit : 0, debit < 0 ? -debit : 0, source, sourceId));
    }

    /// <summary>Invoice: D 3421 TTC / C 7111 HT (delivery fees: 7127) / C 4455 VAT per rate. Credit note: the reverse (HT to the credit-note account).</summary>
    private void Sale(AccountingDocument d, bool credit)
    {
        var sign = credit ? -1 : 1;
        var source = credit ? EntrySource.CreditNote : EntrySource.Invoice;
        var label = $"{(credit ? "Avoir" : "Facture")} {d.Number} {d.Partner.Name}";
        Add(d.Date, JournalKind.Sales, d.Number, A(AccountCatalog.Customers), d.Partner, label, sign * d.Ttc, source, d.Id);
        foreach (var r in d.Rates)
        {
            Add(d.Date, JournalKind.Sales, d.Number, A(credit ? AccountCatalog.SalesCreditNotes : AccountCatalog.SalesGoods), null, label, -sign * (r.Ht - r.ServiceHt), source, d.Id);
            Add(d.Date, JournalKind.Sales, d.Number, A(AccountCatalog.SalesDeliveryFees), null, label, -sign * r.ServiceHt, source, d.Id);
            Add(d.Date, JournalKind.Sales, d.Number, A(AccountCatalog.VatCollected(r.Rate)), null, label, -sign * r.Tax, source, d.Id);
        }
    }

    /// <summary>Supplier invoice: D 6111 HT / D 34552 VAT per rate / C 4411 TTC. Supplier credit note: the reverse (returns 6111, discounts 6119).</summary>
    private void Purchase(AccountingDocument d, bool credit)
    {
        var sign = credit ? -1 : 1;
        var source = credit ? EntrySource.SupplierCreditNote : EntrySource.SupplierInvoice;
        var label = $"{(credit ? "Avoir fournisseur" : "Facture fournisseur")} {d.PartnerReference ?? d.Number} {d.Partner.Name}";
        var htAccount = !credit ? AccountCatalog.PurchasesGoods : d.IsDiscount ? AccountCatalog.PurchasesDiscounts : AccountCatalog.PurchasesReturns;
        foreach (var r in d.Rates)
        {
            Add(d.Date, JournalKind.Purchases, d.Number, A(htAccount), null, label, sign * r.Ht, source, d.Id);
            Add(d.Date, JournalKind.Purchases, d.Number, A(AccountCatalog.VatDeductible(r.Rate)), null, label, sign * r.Tax, source, d.Id);
        }

        Add(d.Date, JournalKind.Purchases, d.Number, A(AccountCatalog.Suppliers), d.Partner, label, -sign * d.Ttc, source, d.Id);
    }

    /// <summary>
    /// DEC-01 price variance: only the stock revaluation is booked (D 3111 / C 6114, reversed when negative); the variance on goods
    /// already sold is already in the purchases account through the supplier invoice or credit note.
    /// </summary>
    private async Task PriceVariancesAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var rows = await (from v in db.PurchasePriceVariances.AsNoTracking()
                          where v.VarianceDate >= @from && v.VarianceDate <= to && v.StockAdjustment != 0
                          join si in db.SupplierInvoices on v.SupplierInvoiceId equals si.Id into sis
                          from si in sis.DefaultIfEmpty()
                          join sc in db.SupplierCreditNotes on v.SupplierCreditNoteId equals sc.Id into scs
                          from sc in scs.DefaultIfEmpty()
                          join pv in db.Variants on v.VariantId equals pv.Id
                          select new { v.Id, v.VarianceDate, v.StockAdjustment, Source = si != null ? si.Number : sc != null ? sc.Number : "", pv.Sku }).ToListAsync(ct);
        foreach (var v in rows)
        {
            var piece = $"REV-{v.Source}";
            var label = $"Réévaluation du stock {v.Sku} ({v.Source})";
            Add(v.VarianceDate, JournalKind.Misc, piece, A(AccountCatalog.StockGoods), null, label, v.StockAdjustment, EntrySource.PriceVariance, v.Id);
            Add(v.VarianceDate, JournalKind.Misc, piece, A(AccountCatalog.StockVariation), null, label, -v.StockAdjustment, EntrySource.PriceVariance, v.Id);
        }
    }

    /// <summary>
    /// Customer collection: D treasury (amount + duty when the customer paid it) / C 3421 amount / C 4458 duty; duty borne by the company:
    /// D 6167 / C 4458. Supplier payment: D 4411 / C treasury. Customer refund: D 3421 / C treasury. Cash → cash journal, others → bank.
    /// </summary>
    private async Task PaymentsAsync(DateOnly from, DateOnly to, Dictionary<Guid, PartnerInfo> customers, Dictionary<Guid, PartnerInfo> suppliers, CancellationToken ct)
    {
        var payments = await db.Payments.AsNoTracking().Where(p => p.Status == PaymentStatus.Validated && p.PaymentDate >= from && p.PaymentDate <= to).ToListAsync(ct);
        foreach (var p in payments)
        {
            var journal = p.Method == PaymentMethod.Cash ? JournalKind.Cash : JournalKind.Bank;
            var treasury = A(AccountCatalog.Payment(p.Method));
            if (p.SupplierId is { } sid)
            {
                var s = suppliers[sid];
                var label = $"Règlement {p.Number} {s.Name}";
                Add(p.PaymentDate, journal, p.Number, A(AccountCatalog.Suppliers), s, label, p.Amount, EntrySource.Payment, p.Id);
                Add(p.PaymentDate, journal, p.Number, treasury, null, label, -p.Amount, EntrySource.Payment, p.Id);
                continue;
            }

            var c = customers[p.CustomerId!.Value];
            if (p.Direction == PaymentDirection.Out)
            {
                var label = $"Remboursement {p.Number} {c.Name}";
                Add(p.PaymentDate, journal, p.Number, A(AccountCatalog.Customers), c, label, p.Amount, EntrySource.Payment, p.Id);
                Add(p.PaymentDate, journal, p.Number, treasury, null, label, -p.Amount, EntrySource.Payment, p.Id);
                continue;
            }

            var text = $"Encaissement {p.Number} {c.Name}";
            Add(p.PaymentDate, journal, p.Number, treasury, null, text, p.CashTotal, EntrySource.Payment, p.Id);
            Add(p.PaymentDate, journal, p.Number, A(AccountCatalog.Customers), c, text, -p.Amount, EntrySource.Payment, p.Id);
            if (p.StampDuty > 0)
            {
                var duty = $"Droit de timbre {p.Number}";
                if (!p.StampDutyChargedToCustomer) Add(p.PaymentDate, journal, p.Number, A(AccountCatalog.StampDutyExpense), null, duty, p.StampDuty, EntrySource.Payment, p.Id);
                Add(p.PaymentDate, journal, p.Number, A(AccountCatalog.StampDutyState), null, duty, -p.StampDuty, EntrySource.Payment, p.Id);
            }
        }
    }

    /// <summary>Manual cash movements: expense D 6125 / C 5161; cash in D 5161 / C 5115; cash out D 5115 / C 5161 (signed amounts).</summary>
    private async Task CashMovementsAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var start = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var rows = await (from m in db.CashMovements.AsNoTracking()
                          where m.PaymentId == null && m.At >= start && m.At < end
                                && (m.Type == CashMovementType.Expense || m.Type == CashMovementType.CashIn || m.Type == CashMovementType.CashOut)
                          join s in db.CashSessions on m.CashSessionId equals s.Id
                          orderby m.At
                          select new { m.Id, m.At, m.Type, m.Amount, m.Reason, Session = s.Number }).ToListAsync(ct);
        var cash = A(AccountCatalog.Payment(PaymentMethod.Cash));
        foreach (var (m, n) in rows.Select((m, i) => (m, i + 1)))
        {
            var date = DateOnly.FromDateTime(m.At);
            var piece = $"{m.Session}/{n}";
            var counterpart = A(m.Type == CashMovementType.Expense ? AccountCatalog.CashExpense : AccountCatalog.CashTransfer);
            var label = $"{(m.Type == CashMovementType.Expense ? "Dépense" : m.Type == CashMovementType.CashIn ? "Apport" : "Retrait")} {m.Reason}".Trim();
            Add(date, JournalKind.Cash, piece, cash, null, label, m.Amount, EntrySource.CashMovement, m.Id);
            Add(date, JournalKind.Cash, piece, counterpart, null, label, -m.Amount, EntrySource.CashMovement, m.Id);
        }
    }

    /// <summary>
    /// LIV-01 carrier remittance: the customer payments it created (contre-remboursement) are cleared from the carrier transit account:
    /// D 5141 remitted / D 6142 carrier fees / C 3488 (remitted + fees). Driver remittances need no entry: their payments are cash or cheques.
    /// </summary>
    private async Task RemittancesAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        var rows = await db.CodRemittances.AsNoTracking().Include(r => r.Lines)
            .Where(r => r.Status == CodRemittanceStatus.Validated && r.Mode == DeliveryMode.Carrier && r.DocumentDate >= from && r.DocumentDate <= to).ToListAsync(ct);
        foreach (var r in rows)
        {
            var lines = r.Lines.Where(l => l.PaymentId != null).ToList();
            var label = $"Remise des fonds {r.Number}";
            Add(r.DocumentDate, JournalKind.Bank, r.Number, A(AccountCatalog.RemittanceBank), null, label, lines.Sum(l => l.Remitted), EntrySource.CodRemittance, r.Id);
            Add(r.DocumentDate, JournalKind.Bank, r.Number, A(AccountCatalog.CarrierFees), null, label, lines.Sum(l => l.CarrierFee), EntrySource.CodRemittance, r.Id);
            Add(r.DocumentDate, JournalKind.Bank, r.Number, A(AccountCatalog.Payment(PaymentMethod.CashOnDelivery)), null, label, -lines.Sum(l => l.Remitted + l.CarrierFee), EntrySource.CodRemittance, r.Id);
        }
    }
}

internal sealed class EntryHandlers(IAppDbContext db, IReportSpreadsheet spreadsheet)
    : IQueryHandler<GetJournalEntries, JournalEntries>, IQueryHandler<ExportEntries, DocumentFile>
{
    public async Task<JournalEntries> Handle(GetJournalEntries q, CancellationToken ct)
    {
        var all = await new EntryGenerator(db).GenerateAsync(q.From, q.To, ct);
        var journals = all.GroupBy(l => (l.Journal, l.JournalCode)).OrderBy(g => g.Key.Journal)
            .Select(g => new JournalTotal(g.Key.Journal, g.Key.JournalCode, g.Sum(l => l.Debit), g.Sum(l => l.Credit), g.Count())).ToList();
        var lines = all.Where(l => (q.Journal is null || l.Journal == q.Journal) && ReportFormat.Matches(q.Page, l.Piece, l.Account, l.Auxiliary, l.PartnerName, l.Label)).ToList();
        return new JournalEntries(q.From, q.To, q.Journal, ReportFormat.Page(lines, q.Page), lines.Sum(l => l.Debit), lines.Sum(l => l.Credit), journals);
    }

    public async Task<DocumentFile> Handle(ExportEntries q, CancellationToken ct)
    {
        var lines = (await new EntryGenerator(db).GenerateAsync(q.From, q.To, ct)).Where(l => q.Journal is null || l.Journal == q.Journal).ToList();
        var sheet = new ReportSheet("Écritures", "Écritures comptables", [$"Période du {ReportFormat.Date(q.From)} au {ReportFormat.Date(q.To)}", "Comptes à valider par le comptable (Paramètres → Comptabilité et conformité)"],
            [
                new("Date", ReportColumnKind.Date), new("Journal"), new("N° pièce"), new("Compte"), new("Compte auxiliaire"), new("Libellé"),
                new("Débit", ReportColumnKind.Money), new("Crédit", ReportColumnKind.Money),
            ],
            lines.Select(l => new object?[] { l.Date, l.JournalCode, l.Piece, l.Account, l.Auxiliary, l.Label, l.Debit, l.Credit }).ToList(),
            ["Total", null, null, null, null, null, lines.Sum(l => l.Debit), lines.Sum(l => l.Credit)]);
        var name = $"ecritures-{(q.Journal is { } j ? j.ToString().ToLowerInvariant() + "-" : "")}{q.From:yyyy-MM-dd}-{q.To:yyyy-MM-dd}";
        return q.Format == EntryExportFormat.Csv
            ? new DocumentFile(ReportFormat.Csv(sheet with { Totals = null }), name + ".csv")
            : new DocumentFile(spreadsheet.Write([sheet]), name + ".xlsx");
    }
}
