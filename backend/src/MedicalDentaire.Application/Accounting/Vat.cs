using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Common;
using MedicalDentaire.Application.Documents;
using MedicalDentaire.Application.Messaging;
using MedicalDentaire.Domain.Accounting;
using MedicalDentaire.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Accounting;

public enum VatSide { Collected, Deductible }

/// <summary>Invoice: VAT of the documents dated in the period; Payment: VAT pro rata of the payments dated in the period.</summary>
public enum VatBasis { Invoice, Payment }

public sealed record VatLine(DateOnly Date, AccountingDocumentKind DocumentKind, Guid DocumentId, string DocumentNumber, string? PartnerReference, DateOnly DocumentDate,
    string PartnerName, string? Ice, string? IdentifiantFiscal, string Description, decimal Rate, decimal Ht, decimal Tax, decimal Ttc,
    string? PaymentNumber, DateOnly? PaymentDate, PaymentMethod? PaymentMethod, string? PaymentInfo);

public sealed record VatRateTotal(decimal Rate, decimal Ht, decimal Tax, decimal Ttc);

public sealed record VatJournal(VatSide Side, VatBasis Basis, VatRegime Regime, DateOnly From, DateOnly To, PagedResult<VatLine> Lines, IReadOnlyList<VatRateTotal> Totals,
    decimal TotalHt, decimal TotalTax, decimal TotalTtc);

public sealed record GetVatJournal(VatSide Side, DateOnly From, DateOnly To, PageRequest Page) : IQuery<VatJournal>;

/// <summary>Collected side: journal of VAT collected; deductible side: « Relevé des déductions » in the DGI layout.</summary>
public sealed record ExportVatJournal(VatSide Side, DateOnly From, DateOnly To) : IQuery<DocumentFile>;

internal sealed class VatHandlers(IAppDbContext db, IReportSpreadsheet spreadsheet)
    : IQueryHandler<GetVatJournal, VatJournal>, IQueryHandler<ExportVatJournal, DocumentFile>
{
    /// <summary>
    /// D73. Collected VAT: débits → per issued invoice (+) and credit note (−) dated in the period; encaissements → per payment dated in the
    /// period, pro rata of the invoice it settles (refund of a credit note: −). Deductible VAT: per payment when the regime is encaissements or the
    /// "deduction on payment" setting is on, else per validated supplier invoice (+) and supplier credit note (−) dated in the period.
    /// </summary>
    internal async Task<(List<VatLine> Lines, VatBasis Basis, VatRegime Regime)> LinesAsync(VatSide side, DateOnly from, DateOnly to, CancellationToken ct)
    {
        Periods.Ensure(from, to);
        var settings = await AccountingSettingsLoader.LoadAsync(db, ct);
        var basis = settings.VatRegime == VatRegime.Encaissements || (side == VatSide.Deductible && settings.DeductibleVatOnPayment) ? VatBasis.Payment : VatBasis.Invoice;
        var data = new AccountingData(db);
        var lines = new List<VatLine>();
        var supplierSide = side == VatSide.Deductible;

        if (basis == VatBasis.Invoice)
        {
            var docs = supplierSide
                ? [.. await data.SupplierInvoicesAsync(from, to, null, ct), .. await data.SupplierCreditNotesAsync(from, to, ct)]
                : (List<AccountingDocument>)[.. await data.InvoicesAsync(from, to, null, ct), .. await data.CreditNotesAsync(from, to, null, ct)];
            var payments = await PaymentsOfAsync(docs.Select(d => d.Id).ToList(), ct);
            foreach (var d in docs)
            {
                var sign = d.Kind is AccountingDocumentKind.CreditNote or AccountingDocumentKind.SupplierCreditNote ? -1 : 1;
                var info = payments.TryGetValue(d.Id, out var paid) ? string.Join(", ", paid.Select(p => $"{ReportFormat.Date(p.Date)} {ReportFormat.Method(p.Method)}")) : null;
                var last = paid?.OrderBy(p => p.Date).LastOrDefault();
                lines.AddRange(d.Rates.Select(r => Line(d.Date, d, r, sign, last?.Number, last?.Date, last?.Method, info)));
            }
        }
        else
        {
            var allocations = await data.AllocationsAsync(from, to, supplierSide, ct);
            var ids = allocations.Select(a => a.DocumentId).Distinct().ToList();
            var docs = (supplierSide
                    ? await data.SupplierInvoicesAsync(null, null, ids, ct)
                    : [.. await data.InvoicesAsync(null, null, ids, ct), .. await data.CreditNotesAsync(null, null, ids, ct)])
                .ToDictionary(d => d.Id);
            foreach (var a in allocations)
            {
                if (!docs.TryGetValue(a.DocumentId, out var d)) continue;
                var sign = d.Kind == AccountingDocumentKind.CreditNote ? -1 : 1;
                lines.AddRange(AccountingData.Prorate(a.Amount, d).Select(r => Line(a.Date, d, r, sign, a.Number, a.Date, a.Method, $"{ReportFormat.Date(a.Date)} {ReportFormat.Method(a.Method)}")));
            }
        }

        return (lines.OrderBy(l => l.Date).ThenBy(l => l.DocumentNumber).ThenByDescending(l => l.Rate).ToList(), basis, settings.VatRegime);
    }

    private static VatLine Line(DateOnly date, AccountingDocument d, RateAmounts r, int sign, string? paymentNumber, DateOnly? paymentDate, PaymentMethod? method, string? info) =>
        new(date, d.Kind, d.Id, d.Number, d.PartnerReference, d.Date, d.Partner.Name, d.Partner.Ice, d.Partner.IdentifiantFiscal, d.Description, r.Rate,
            sign * r.Ht, sign * r.Tax, sign * r.Ttc, paymentNumber, paymentDate, method, info);

    private async Task<Dictionary<Guid, List<AllocatedPayment>>> PaymentsOfAsync(IReadOnlyCollection<Guid> documentIds, CancellationToken ct)
    {
        var rows = await (from a in db.PaymentAllocations.AsNoTracking()
                          join p in db.Payments on a.PaymentId equals p.Id
                          where p.Status == PaymentStatus.Validated && documentIds.Contains((a.InvoiceId ?? a.SupplierInvoiceId ?? a.CreditNoteId)!.Value)
                          select new AllocatedPayment(p.Id, p.Number, p.PaymentDate, p.Method, (a.InvoiceId ?? a.SupplierInvoiceId ?? a.CreditNoteId)!.Value, a.Amount)).ToListAsync(ct);
        return rows.GroupBy(r => r.DocumentId).ToDictionary(g => g.Key, g => g.ToList());
    }

    public async Task<VatJournal> Handle(GetVatJournal q, CancellationToken ct)
    {
        var (lines, basis, regime) = await LinesAsync(q.Side, q.From, q.To, ct);
        var filtered = lines.Where(l => ReportFormat.Matches(q.Page, l.DocumentNumber, l.PartnerName, l.PartnerReference, l.Ice, l.PaymentNumber)).ToList();
        var totals = lines.GroupBy(l => l.Rate).OrderByDescending(g => g.Key).Select(g => new VatRateTotal(g.Key, g.Sum(l => l.Ht), g.Sum(l => l.Tax), g.Sum(l => l.Ttc))).ToList();
        return new VatJournal(q.Side, basis, regime, q.From, q.To, ReportFormat.Page(filtered, q.Page), totals, lines.Sum(l => l.Ht), lines.Sum(l => l.Tax), lines.Sum(l => l.Ttc));
    }

    public async Task<DocumentFile> Handle(ExportVatJournal q, CancellationToken ct)
    {
        var (lines, basis, regime) = await LinesAsync(q.Side, q.From, q.To, ct);
        var subtitle = new List<string>
        {
            $"Période du {ReportFormat.Date(q.From)} au {ReportFormat.Date(q.To)}",
            $"Régime : {(regime == VatRegime.Debits ? "débits" : "encaissements")} — base : {(basis == VatBasis.Invoice ? "factures de la période" : "paiements de la période")} (à valider par le comptable)",
        };
        var totals = lines.GroupBy(l => l.Rate).OrderByDescending(g => g.Key).Select(g => new object?[]
            { $"Total TVA {g.Key:0.##} %", null, null, null, null, null, null, g.Sum(l => l.Ht), g.Key / 100m, g.Sum(l => l.Tax), g.Sum(l => l.Ttc), null, null }).ToList();
        ReportSheet sheet;
        if (q.Side == VatSide.Deductible)
        {
            // Relevé des déductions: the DGI column order (N° d'ordre, facture, date, désignation, fournisseur, IF, ICE, HT, taux, TVA, TTC, mode et date de paiement).
            var rows = lines.Select((l, i) => new object?[]
            {
                i + 1, l.PartnerReference ?? l.DocumentNumber, l.DocumentDate, l.Description, l.PartnerName, l.IdentifiantFiscal, l.Ice,
                l.Ht, l.Rate / 100m, l.Tax, l.Ttc, l.PaymentMethod is { } m ? ReportFormat.Method(m) : null, l.PaymentDate,
            }).ToList();
            sheet = new ReportSheet("Relevé des déductions", "Relevé des déductions", subtitle,
                [
                    new("N° d'ordre", ReportColumnKind.Integer), new("N° facture"), new("Date facture", ReportColumnKind.Date), new("Désignation des biens et services"),
                    new("Fournisseur"), new("IF"), new("ICE"), new("Montant HT", ReportColumnKind.Money), new("Taux", ReportColumnKind.Percent),
                    new("Montant TVA", ReportColumnKind.Money), new("Montant TTC", ReportColumnKind.Money), new("Mode de paiement"), new("Date de paiement", ReportColumnKind.Date),
                ],
                [.. rows, .. totals],
                ["Total", null, null, null, null, null, null, lines.Sum(l => l.Ht), null, lines.Sum(l => l.Tax), lines.Sum(l => l.Ttc), null, null]);
        }
        else
        {
            var rows = lines.Select(l => new object?[]
            {
                l.Date, l.DocumentNumber, l.DocumentDate, l.PartnerName, l.Ice, l.IdentifiantFiscal, l.PaymentNumber,
                l.Ht, l.Rate / 100m, l.Tax, l.Ttc, l.PaymentMethod is { } m ? ReportFormat.Method(m) : null, l.PaymentDate,
            }).ToList();
            sheet = new ReportSheet("TVA collectée", "Journal de la TVA collectée", subtitle,
                [
                    new("Date", ReportColumnKind.Date), new("N° pièce"), new("Date facture", ReportColumnKind.Date), new("Client"), new("ICE"), new("IF"), new("N° encaissement"),
                    new("Montant HT", ReportColumnKind.Money), new("Taux", ReportColumnKind.Percent), new("Montant TVA", ReportColumnKind.Money), new("Montant TTC", ReportColumnKind.Money),
                    new("Mode de paiement"), new("Date de paiement", ReportColumnKind.Date),
                ],
                [.. rows, .. totals],
                ["Total", null, null, null, null, null, null, lines.Sum(l => l.Ht), null, lines.Sum(l => l.Tax), lines.Sum(l => l.Ttc), null, null]);
        }

        var name = q.Side == VatSide.Deductible ? "releve-deductions" : "tva-collectee";
        return new DocumentFile(spreadsheet.Write([sheet]), $"{name}-{q.From:yyyy-MM-dd}-{q.To:yyyy-MM-dd}.xlsx");
    }
}
