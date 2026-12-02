namespace MedicalDentaire.Domain.Common;

/// <summary>
/// Rounding rules for amounts. Lines are rounded to 2 decimals (away from zero, the usual
/// commercial rule); document totals are sums of rounded lines so the printed lines always
/// add up to the printed total.
/// </summary>
public static class Money
{
    public static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static LineAmounts ComputeLine(decimal quantity, decimal unitPriceHt, decimal discountPercent, decimal taxRate)
    {
        if (quantity < 0) throw new DomainException("NEGATIVE_QUANTITY", "Quantity cannot be negative.");
        if (discountPercent is < 0 or > 100) throw new DomainException("INVALID_DISCOUNT", "Discount must be between 0 and 100.");
        var gross = quantity * unitPriceHt;
        var totalHt = Round(gross * (1 - (discountPercent / 100m)));
        var totalTax = Round(totalHt * taxRate / 100m);
        return new LineAmounts(totalHt, totalTax, totalHt + totalTax);
    }
}

public readonly record struct LineAmounts(decimal TotalHt, decimal TotalTax, decimal TotalTtc);
