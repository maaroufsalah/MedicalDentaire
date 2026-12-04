namespace MedicalDentaire.Domain.Common;

/// <summary>VAT summary of one rate: base HT and tax, both sums of the rounded lines of that rate.</summary>
public readonly record struct VatBreakdown(decimal Rate, decimal BaseHt, decimal Tax);

/// <summary>
/// Totals of a priced document. Lines are rounded to the centime first (<see cref="Money.ComputeLine"/>) and every
/// total is a sum of rounded lines, so the printed lines, the VAT summary per rate and the totals always agree.
/// </summary>
public static class DocumentTotals
{
    public static LineAmounts Sum(IEnumerable<LineAmounts> lines)
    {
        decimal ht = 0, tax = 0, ttc = 0;
        foreach (var l in lines)
        {
            ht += l.TotalHt;
            tax += l.TotalTax;
            ttc += l.TotalTtc;
        }

        return new LineAmounts(ht, tax, ttc);
    }

    /// <summary>VAT per rate, lowest rate first, from the rounded lines (no second rounding on the grouped base).</summary>
    public static IReadOnlyList<VatBreakdown> VatByRate<T>(IEnumerable<T> lines, Func<T, decimal> rate, Func<T, decimal> totalHt, Func<T, decimal> totalTax) =>
        lines.GroupBy(rate).OrderBy(g => g.Key).Select(g => new VatBreakdown(g.Key, g.Sum(totalHt), g.Sum(totalTax))).ToList();
}
