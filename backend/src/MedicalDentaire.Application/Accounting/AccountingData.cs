using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Accounting;

public enum AccountingDocumentKind { Invoice, CreditNote, SupplierInvoice, SupplierCreditNote }

/// <summary>VAT breakdown of a document for one rate (sums of its rounded lines). <see cref="ServiceHt"/>: delivery fee lines.</summary>
public sealed record RateAmounts(decimal Rate, decimal Ht, decimal Tax, decimal ServiceHt = 0)
{
    public decimal Ttc => Ht + Tax;
}

public sealed record PartnerInfo(Guid Id, string Code, string Name, string? Ice, string? IdentifiantFiscal);

/// <summary>A posted invoice-like document with its per-rate amounts, positive for invoices and credit notes alike.</summary>
public sealed record AccountingDocument(
    AccountingDocumentKind Kind, Guid Id, string Number, DateOnly Date, PartnerInfo Partner, string? PartnerReference, string Description,
    IReadOnlyList<RateAmounts> Rates, bool IsDiscount = false)
{
    public decimal Ht => Rates.Sum(r => r.Ht);
    public decimal Tax => Rates.Sum(r => r.Tax);
    public decimal Ttc => Rates.Sum(r => r.Ttc);
}

/// <summary>A validated payment allocated to a document (invoice, supplier invoice, or credit note for a customer refund).</summary>
public sealed record AllocatedPayment(Guid PaymentId, string Number, DateOnly Date, PaymentMethod Method, Guid DocumentId, decimal Amount);

/// <summary>Reads the posted documents and payments the accounting reports are built from (no tracking, tenant-filtered).</summary>
internal sealed class AccountingData(IAppDbContext db)
{
    private Dictionary<Guid, PartnerInfo>? _customers;
    private Dictionary<Guid, PartnerInfo>? _suppliers;

    public async Task<Dictionary<Guid, PartnerInfo>> CustomersAsync(CancellationToken ct) =>
        _customers ??= await db.Customers.AsNoTracking().IgnoreQueryFilters([Common.QueryFilters.SoftDelete])
            .Select(c => new PartnerInfo(c.Id, c.Code, c.Name, c.Ice, c.IdentifiantFiscal)).ToDictionaryAsync(c => c.Id, ct);

    public async Task<Dictionary<Guid, PartnerInfo>> SuppliersAsync(CancellationToken ct) =>
        _suppliers ??= await db.Suppliers.AsNoTracking().IgnoreQueryFilters([Common.QueryFilters.SoftDelete])
            .Select(c => new PartnerInfo(c.Id, c.Code, c.Name, c.Ice, c.IdentifiantFiscal)).ToDictionaryAsync(c => c.Id, ct);

    /// <summary>Issued customer invoices dated in the period, or with the given ids.</summary>
    public async Task<List<AccountingDocument>> InvoicesAsync(DateOnly? from, DateOnly? to, IReadOnlyCollection<Guid>? ids, CancellationToken ct)
    {
        var q = db.Invoices.AsNoTracking().Include(i => i.Lines).Where(i => i.Status != InvoiceStatus.Draft && i.Status != InvoiceStatus.Cancelled);
        q = ids is null ? q.Where(i => i.DocumentDate >= from && i.DocumentDate <= to) : q.Where(i => ids.Contains(i.Id));
        var customers = await CustomersAsync(ct);
        return (await q.ToListAsync(ct)).Select(i => new AccountingDocument(AccountingDocumentKind.Invoice, i.Id, i.Number, i.DocumentDate, customers[i.CustomerId], null,
            Describe(i.Lines), Rates(i.Lines, l => ((InvoiceLine)l).ShipmentId != null))).ToList();
    }

    public async Task<List<AccountingDocument>> CreditNotesAsync(DateOnly? from, DateOnly? to, IReadOnlyCollection<Guid>? ids, CancellationToken ct)
    {
        var q = db.CreditNotes.AsNoTracking().Include(i => i.Lines).Where(i => i.Status == CreditNoteStatus.Issued);
        q = ids is null ? q.Where(i => i.DocumentDate >= from && i.DocumentDate <= to) : q.Where(i => ids.Contains(i.Id));
        var customers = await CustomersAsync(ct);
        return (await q.ToListAsync(ct)).Select(i => new AccountingDocument(AccountingDocumentKind.CreditNote, i.Id, i.Number, i.DocumentDate, customers[i.CustomerId], null,
            i.Reason, Rates(i.Lines))).ToList();
    }

    public async Task<List<AccountingDocument>> SupplierInvoicesAsync(DateOnly? from, DateOnly? to, IReadOnlyCollection<Guid>? ids, CancellationToken ct)
    {
        var q = db.SupplierInvoices.AsNoTracking().Include(i => i.Lines).Where(i => i.Status != SupplierInvoiceStatus.Draft && i.Status != SupplierInvoiceStatus.Cancelled);
        q = ids is null ? q.Where(i => i.DocumentDate >= from && i.DocumentDate <= to) : q.Where(i => ids.Contains(i.Id));
        var suppliers = await SuppliersAsync(ct);
        return (await q.ToListAsync(ct)).Select(i => new AccountingDocument(AccountingDocumentKind.SupplierInvoice, i.Id, i.Number, i.DocumentDate, suppliers[i.SupplierId],
            i.SupplierReference, Describe(i.Lines), Rates(i.Lines))).ToList();
    }

    public async Task<List<AccountingDocument>> SupplierCreditNotesAsync(DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var q = db.SupplierCreditNotes.AsNoTracking().Include(i => i.Lines)
            .Where(i => i.Status == SupplierCreditNoteStatus.Validated && i.DocumentDate >= from && i.DocumentDate <= to);
        var suppliers = await SuppliersAsync(ct);
        return (await q.ToListAsync(ct)).Select(i => new AccountingDocument(AccountingDocumentKind.SupplierCreditNote, i.Id, i.Number, i.DocumentDate, suppliers[i.SupplierId],
            i.SupplierReference, i.Reason, Rates(i.Lines), i.Type == SupplierCreditNoteType.Discount)).ToList();
    }

    /// <summary>Validated payments dated in the period, allocated to customer invoices (In), supplier invoices (Out) or credit notes (refunds).</summary>
    public async Task<List<AllocatedPayment>> AllocationsAsync(DateOnly from, DateOnly to, bool supplierSide, CancellationToken ct)
    {
        var q = from a in db.PaymentAllocations.AsNoTracking()
                join p in db.Payments on a.PaymentId equals p.Id
                where p.Status == PaymentStatus.Validated && p.PaymentDate >= @from && p.PaymentDate <= to
                      && (supplierSide ? a.SupplierInvoiceId != null : a.SupplierInvoiceId == null)
                select new AllocatedPayment(p.Id, p.Number, p.PaymentDate, p.Method, (a.InvoiceId ?? a.SupplierInvoiceId ?? a.CreditNoteId)!.Value, a.Amount);
        return await q.ToListAsync(ct);
    }

    private static string Describe(IEnumerable<PricedLine> lines)
    {
        var list = lines.OrderBy(l => l.Position).ToList();
        if (list.Count == 0) return "";
        var first = list[0].Description;
        return list.Count == 1 ? first : $"{first} (+{list.Count - 1})";
    }

    private static List<RateAmounts> Rates(IEnumerable<PricedLine> lines, Func<PricedLine, bool>? isService = null) =>
        lines.GroupBy(l => l.TaxRate).OrderByDescending(g => g.Key)
            .Select(g => new RateAmounts(g.Key, g.Sum(l => l.TotalHt), g.Sum(l => l.TotalTax), isService is null ? 0 : g.Where(isService).Sum(l => l.TotalHt))).ToList();

    /// <summary>
    /// Pro-rata of a payment over the rates of the document it settles: tax_r = round2(amount × tax_r / TTC), HT_r = round2(amount × HT_r / TTC);
    /// the first (highest) rate absorbs the rounding so that Σ (HT + TVA) = amount exactly.
    /// </summary>
    public static List<RateAmounts> Prorate(decimal amount, AccountingDocument doc)
    {
        var ttc = doc.Ttc;
        if (ttc == 0) return [new RateAmounts(0, amount, 0)];
        var parts = doc.Rates.Select(r => new RateAmounts(r.Rate, Money.Round(amount * r.Ht / ttc), Money.Round(amount * r.Tax / ttc))).ToList();
        var gap = amount - parts.Sum(p => p.Ttc);
        if (gap != 0) parts[0] = parts[0] with { Ht = parts[0].Ht + gap };
        return parts;
    }
}
