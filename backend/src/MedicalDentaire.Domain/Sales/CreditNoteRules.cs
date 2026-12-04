using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Sales;

/// <summary>
/// What an invoice line can still give to a credit note: its quantity and amounts, and what issued credit notes already took.
/// </summary>
public readonly record struct CreditBase(decimal InvoicedQuantity, LineAmounts Invoiced, decimal CreditedQuantity, LineAmounts Credited);

/// <summary>A credit note corrects an issued invoice: it never credits more than what was invoiced and not yet credited.</summary>
public static class CreditNoteRules
{
    /// <summary>Quantity of an invoice line that can still be credited.</summary>
    public static decimal Creditable(decimal invoiced, decimal alreadyCredited) => Math.Max(0, invoiced - alreadyCredited);

    public static bool IsTooLarge(decimal requested, decimal invoiced, decimal alreadyCredited) => requested > Creditable(invoiced, alreadyCredited);

    /// <summary>
    /// Part of a credit note applied to its own invoice at issue: what is still owed on it, at most the credit's total.
    /// The rest stays as customer credit (allocated to another invoice or refunded).
    /// </summary>
    public static decimal AppliedToInvoice(decimal creditTotal, decimal invoiceBalance) => Math.Min(creditTotal, Math.Max(0, invoiceBalance));

    /// <summary>
    /// Amounts of a credit line (D147, CORE-02). Each line is rounded on its own, so partial credits of one invoice line could
    /// add up to a few centimes more than invoiced: a credit never takes more than what remains of the line (HT and VAT), and
    /// the credit that takes the last units of the line takes exactly that remainder.
    /// </summary>
    public static LineAmounts CreditedAmounts(LineAmounts computed, decimal quantity, CreditBase line)
    {
        var remainingHt = Math.Max(0, line.Invoiced.TotalHt - line.Credited.TotalHt);
        var remainingTax = Math.Max(0, line.Invoiced.TotalTax - line.Credited.TotalTax);
        if (line.CreditedQuantity + quantity >= line.InvoicedQuantity) return new LineAmounts(remainingHt, remainingTax, remainingHt + remainingTax);
        var ht = Math.Min(computed.TotalHt, remainingHt);
        var tax = Math.Min(computed.TotalTax, remainingTax);
        return new LineAmounts(ht, tax, ht + tax);
    }
}
