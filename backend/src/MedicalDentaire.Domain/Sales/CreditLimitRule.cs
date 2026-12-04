namespace MedicalDentaire.Domain.Sales;

/// <summary>
/// Customer outstanding (encours) against its credit limit. A limit of 0 means "no limit set".
/// Outstanding = unpaid balance of issued invoices + TTC value committed but not invoiced − unallocated advances
/// − available credit notes, never below zero.
/// </summary>
public static class CreditLimitRule
{
    public static decimal Outstanding(decimal invoicesBalance, decimal uninvoiced, decimal advances, decimal availableCredit) =>
        Math.Max(0, invoicesBalance + uninvoiced - advances - availableCredit);

    /// <summary>What can still be committed; null when the customer has no limit.</summary>
    public static decimal? Remaining(decimal limit, decimal outstanding) => limit > 0 ? limit - outstanding : null;

    /// <summary>True when committing <paramref name="amount"/> more would go beyond the limit (reaching it exactly is allowed).</summary>
    public static bool IsExceeded(decimal limit, decimal outstanding, decimal amount) => limit > 0 && outstanding + amount > limit;
}
