using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Partners;

internal sealed partial class PartnerHandlers
{
    /// <summary>
    /// Open balance: what the customer owes (issued invoices not paid or credited) minus payments not yet
    /// allocated (an advance) and credit notes not yet used (customer credit). For a supplier: what we owe on validated
    /// invoices minus unallocated payments and the available part of its credit notes.
    /// </summary>
    private async partial Task<Dictionary<Guid, decimal>> BalancesAsync(PartnerKind kind, List<Guid> ids, CancellationToken ct)
    {
        if (kind == PartnerKind.Customer)
        {
            var owed = await db.Invoices.Where(i => ids.Contains(i.CustomerId) && i.Status != InvoiceStatus.Draft && i.Status != InvoiceStatus.Cancelled)
                .GroupBy(i => i.CustomerId).Select(g => new { g.Key, Sum = g.Sum(i => i.TotalTtc - i.PaidAmount - i.CreditedAmount) }).ToDictionaryAsync(x => x.Key, x => x.Sum, ct);
            var advances = await db.Payments.Where(p => p.CustomerId != null && ids.Contains(p.CustomerId.Value) && p.Status == PaymentStatus.Validated && p.Direction == PaymentDirection.In)
                .GroupBy(p => p.CustomerId!.Value).Select(g => new { g.Key, Sum = g.Sum(p => p.Amount - p.Allocations.Sum(a => a.Amount)) }).ToDictionaryAsync(x => x.Key, x => x.Sum, ct);
            var credit = await db.CreditNotes.Where(c => ids.Contains(c.CustomerId) && c.Status == CreditNoteStatus.Issued)
                .GroupBy(c => c.CustomerId).Select(g => new { g.Key, Sum = g.Sum(c => c.TotalTtc - c.AllocatedAmount - c.RefundedAmount) }).ToDictionaryAsync(x => x.Key, x => x.Sum, ct);
            return ids.ToDictionary(id => id, id => owed.GetValueOrDefault(id) - advances.GetValueOrDefault(id) - credit.GetValueOrDefault(id));
        }

        var due = await db.SupplierInvoices.Where(i => ids.Contains(i.SupplierId) && i.Status != SupplierInvoiceStatus.Draft && i.Status != SupplierInvoiceStatus.Cancelled)
            .GroupBy(i => i.SupplierId).Select(g => new { g.Key, Sum = g.Sum(i => i.TotalTtc - i.PaidAmount - i.CreditedAmount) }).ToDictionaryAsync(x => x.Key, x => x.Sum, ct);
        var paidAhead = await db.Payments.Where(p => p.SupplierId != null && ids.Contains(p.SupplierId.Value) && p.Status == PaymentStatus.Validated && p.Direction == PaymentDirection.Out)
            .GroupBy(p => p.SupplierId!.Value).Select(g => new { g.Key, Sum = g.Sum(p => p.Amount - p.Allocations.Sum(a => a.Amount)) }).ToDictionaryAsync(x => x.Key, x => x.Sum, ct);
        var supplierCredit = await db.SupplierCreditNotes.Where(c => ids.Contains(c.SupplierId) && c.Status == SupplierCreditNoteStatus.Validated)
            .GroupBy(c => c.SupplierId).Select(g => new { g.Key, Sum = g.Sum(c => c.TotalTtc - c.AllocatedAmount) }).ToDictionaryAsync(x => x.Key, x => x.Sum, ct);
        return ids.ToDictionary(id => id, id => due.GetValueOrDefault(id) - paidAhead.GetValueOrDefault(id) - supplierCredit.GetValueOrDefault(id));
    }
}
