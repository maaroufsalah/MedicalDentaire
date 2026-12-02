namespace MedicalDentaire.Domain.Common;

/// <summary>
/// Priced line shared by purchase and sales documents: quantity × unit price HT, discount, VAT.
/// Totals are recomputed from the inputs, never typed in.
/// </summary>
public abstract class PricedLine : TenantEntity
{
    public Guid VariantId { get; set; }
    public string Description { get; set; } = "";
    public decimal Quantity { get; set; }
    public decimal UnitPriceHt { get; set; }
    public decimal DiscountPercent { get; set; }
    public decimal TaxRate { get; set; }
    public decimal TotalHt { get; set; }
    public decimal TotalTax { get; set; }
    public decimal TotalTtc { get; set; }
    public int Position { get; set; }

    /// <summary>Net unit price after discount, used as receipt cost.</summary>
    public decimal NetUnitPrice => UnitPriceHt * (1 - (DiscountPercent / 100m));

    public void Recompute()
    {
        var amounts = Money.ComputeLine(Quantity, UnitPriceHt, DiscountPercent, TaxRate);
        TotalHt = amounts.TotalHt;
        TotalTax = amounts.TotalTax;
        TotalTtc = amounts.TotalTtc;
    }
}

/// <summary>Header totals of a priced document (sums of rounded lines).</summary>
public abstract class PricedDocument : TenantEntity
{
    public string Number { get; set; } = "";
    public DateOnly DocumentDate { get; set; }
    public string? Notes { get; set; }
    public decimal TotalHt { get; set; }
    public decimal TotalTax { get; set; }
    public decimal TotalTtc { get; set; }
    public uint Version { get; set; }

    protected void SumLines(IEnumerable<PricedLine> lines)
    {
        var list = lines.ToList();
        foreach (var line in list) line.Recompute();
        TotalHt = list.Sum(l => l.TotalHt);
        TotalTax = list.Sum(l => l.TotalTax);
        TotalTtc = list.Sum(l => l.TotalTtc);
    }
}
