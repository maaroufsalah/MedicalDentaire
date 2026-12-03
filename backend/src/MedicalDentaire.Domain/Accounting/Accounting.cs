using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Accounting;

/// <summary>VAT regime of the company: VAT due when invoiced (débits) or when collected (encaissements).</summary>
public enum VatRegime { Debits, Encaissements }

/// <summary>How the stamp duty amount is rounded.</summary>
public enum StampDutyRounding
{
    /// <summary>To the centime, half away from zero.</summary>
    Cent,

    /// <summary>Up to the next whole dirham.</summary>
    DirhamUp,

    /// <summary>To the nearest whole dirham.</summary>
    DirhamNearest,
}

/// <summary>
/// Accounting and Moroccan compliance settings of a tenant (one row, created on first save). Every regulatory value
/// (rates, delays, buckets) lives here, never in code: the defaults below are only the starting point the
/// accountant validates.
/// </summary>
public sealed class AccountingSettings : TenantEntity
{
    /// <summary>Droit de timbre on cash collections of invoices.</summary>
    public bool StampDutyEnabled { get; set; }
    public decimal StampDutyRate { get; set; } = 0.25m;
    public StampDutyRounding StampDutyRounding { get; set; } = StampDutyRounding.Cent;
    public decimal? StampDutyMinimum { get; set; }

    /// <summary>True: the duty is added to what the customer pays; false: the company bears it (expense).</summary>
    public bool StampDutyChargedToCustomer { get; set; } = true;

    /// <summary>Law 69-21: payment delay used when the partner has no payment term.</summary>
    public int DefaultPaymentDays { get; set; } = 60;

    /// <summary>Upper bounds (days past due) of the aged-balance buckets; the last bucket is "more than the last bound".</summary>
    public List<int> AgingBuckets { get; set; } = [30, 60, 90];

    /// <summary>Late-payment fine (informative only): rate of the first month late and of each further month, in %.</summary>
    public decimal LateFineFirstMonthRate { get; set; } = 3m;
    public decimal LateFineNextMonthRate { get; set; } = 0.85m;

    public VatRegime VatRegime { get; set; } = VatRegime.Debits;

    /// <summary>Deductible VAT is taken in the month of payment (whatever the regime) when true.</summary>
    public bool DeductibleVatOnPayment { get; set; } = true;

    /// <summary>Period close: documents dated on or before this date can no longer be created, changed, validated or cancelled.</summary>
    public DateOnly? LockDate { get; set; }
    public uint Version { get; set; }

    public decimal StampDuty(decimal amount) => StampDutyRule.Compute(amount, StampDutyRate, StampDutyRounding, StampDutyMinimum);

    /// <summary>Cash to ask the customer for an amount due: the duty comes on top only when it is charged to the customer.</summary>
    public decimal CashToCollect(decimal due) =>
        StampDutyEnabled && StampDutyChargedToCustomer ? due + StampDuty(due) : due;

    /// <summary>
    /// Splits cash handed over (collected on the road, remitted later) into the payment amount and its duty, so the
    /// drawer total (amount + duty charged on top) always equals the cash received. Charged to the customer: the duty
    /// is the one of the largest amount it covers (same rule as the counter); a centime left by rounding stays in the
    /// amount rather than vanishing. Borne by the company: the whole cash settles invoices and the duty is an expense.
    /// </summary>
    public (decimal Amount, decimal Duty) SplitCash(decimal cash)
    {
        if (!StampDutyEnabled || cash <= 0) return (cash, 0);
        if (!StampDutyChargedToCustomer) return (cash, StampDuty(cash));
        var duty = StampDuty(StampDutyRule.CoverableAmount(cash, StampDuty));
        return (cash - duty, duty);
    }
}

public static class StampDutyRule
{
    /// <summary>Duty = amount × rate / 100, rounded per the setting, at least the minimum (when set); 0 for nothing collected.</summary>
    public static decimal Compute(decimal amount, decimal ratePercent, StampDutyRounding rounding, decimal? minimum)
    {
        if (amount <= 0 || ratePercent <= 0) return 0;
        var raw = amount * ratePercent / 100m;
        var duty = rounding switch
        {
            StampDutyRounding.DirhamUp => Math.Ceiling(raw),
            StampDutyRounding.DirhamNearest => Math.Round(raw, 0, MidpointRounding.AwayFromZero),
            _ => Money.Round(raw),
        };
        return minimum is { } min && min > 0 && duty < min ? min : duty;
    }

    /// <summary>
    /// Largest amount that can be allocated from <paramref name="tendered"/> cash when the duty is added on top:
    /// amount + duty(amount) ≤ tendered. amount + duty(amount) grows with the amount, so a binary search on centimes finds it.
    /// </summary>
    public static decimal CoverableAmount(decimal tendered, Func<decimal, decimal> duty)
    {
        if (tendered <= 0) return 0;
        long low = 0, high = (long)Math.Floor(tendered * 100m);
        while (low < high)
        {
            var mid = (low + high + 1) / 2;
            var amount = mid / 100m;
            if (amount + duty(amount) <= tendered) low = mid;
            else high = mid - 1;
        }

        return low / 100m;
    }
}

public static class LatePaymentFine
{
    /// <summary>
    /// Informative fine of law 69-21 on an amount paid late: months late = ceil(days / 30);
    /// fine = amount × (first-month rate + next-month rate × (months − 1)) / 100, rounded to the centime.
    /// </summary>
    public static decimal Compute(decimal amount, int daysLate, decimal firstMonthRate, decimal nextMonthRate)
    {
        if (amount <= 0 || daysLate <= 0) return 0;
        var months = (daysLate + 29) / 30;
        return Money.Round(amount * (firstMonthRate + (nextMonthRate * (months - 1))) / 100m);
    }
}

/// <summary>
/// Account (CGNC) or journal code used by the accounting export, by key (see the catalogue in the application layer):
/// "customers", "vat.collected.20", "payment.Cash", "journal.sales"…
/// </summary>
public sealed class AccountMapping : TenantEntity
{
    public string Key { get; set; } = "";
    public string Account { get; set; } = "";
}

public enum PeriodAction { Close, Reopen }

/// <summary>History of period closes and reopenings (who, when, from which lock date to which, why).</summary>
public sealed class PeriodClosure : TenantEntity
{
    public PeriodAction Action { get; set; }
    public DateOnly? PreviousLockDate { get; set; }
    public DateOnly? LockDate { get; set; }
    public string? Reason { get; set; }
    public Guid? UserId { get; set; }
    public DateTime At { get; set; }
}
