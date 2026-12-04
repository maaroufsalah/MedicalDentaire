namespace MedicalDentaire.Domain.Sales;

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
}
