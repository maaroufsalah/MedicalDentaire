namespace MedicalDentaire.Domain.Sales;

/// <summary>A price of a price list from a minimum quantity (quantity break).</summary>
public readonly record struct PriceBreak(decimal MinQuantity, decimal PriceHt);

/// <summary>
/// Unit price HT of a variant for a quantity: the price-list break with the highest minimum quantity that the quantity
/// reaches (a quantity below 1 counts as 1, so the first break always applies to a single unit); without any matching
/// break, the variant's base sale price.
/// </summary>
public static class PriceResolver
{
    public static decimal Resolve(IEnumerable<PriceBreak> breaks, decimal quantity, decimal basePrice)
    {
        var reached = Math.Max(quantity, 1);
        var best = breaks.Where(b => b.MinQuantity <= reached).OrderByDescending(b => b.MinQuantity).Select(b => (decimal?)b.PriceHt).FirstOrDefault();
        return best ?? basePrice;
    }
}
