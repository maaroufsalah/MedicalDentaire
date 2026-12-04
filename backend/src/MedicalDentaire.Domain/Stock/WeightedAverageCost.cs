using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Stock;

/// <summary>
/// Weighted average cost (CUMP) per variant, across warehouses. Kept to 4 decimals: the cost is a unit value
/// multiplied by quantities later, and 2 decimals would drift on large stocks.
/// </summary>
public static class WeightedAverageCost
{
    public static decimal RoundCost(decimal value) => Math.Round(value, 4, MidpointRounding.AwayFromZero);

    /// <summary>
    /// CUMP after a receipt: (on hand × CUMP + received × unit cost) / (on hand + received). With nothing (or a negative
    /// quantity) on hand, the old cost means nothing any more and the receipt cost becomes the CUMP.
    /// </summary>
    public static decimal AfterReceipt(decimal onHand, decimal averageCost, decimal quantity, decimal unitCost)
    {
        if (onHand <= 0) return unitCost;
        return RoundCost(((onHand * averageCost) + (quantity * unitCost)) / (onHand + quantity));
    }

    /// <summary>
    /// Units of a receipt line still on the shelf when its cost changes later: the quantity whose cost changed, capped by
    /// what the receipt brought (net of returns), by what is on hand for its lot (or the variant) and by the variant's stock.
    /// The CUMP mixes receipts, so units sold are assumed to be the oldest ones first.
    /// </summary>
    public static decimal UnitsStillInStock(decimal quantity, decimal receivedNetOfReturns, decimal shelf, decimal onHand) =>
        Math.Max(0, Math.Min(quantity, Math.Min(Math.Max(0, receivedNetOfReturns), Math.Min(shelf, onHand))));

    /// <summary>
    /// Applies a unit cost change (+ dearer, − cheaper) known after the receipt on <paramref name="quantity"/> units, of
    /// which <paramref name="inStock"/> are still on hand. The part in stock moves the CUMP (never below zero); the rest
    /// (sold units, rounding of the CUMP) is the price variance, so revaluation + variance = quantity × difference.
    /// </summary>
    public static CostRevaluation Revalue(decimal onHand, decimal averageCost, decimal quantity, decimal inStock, decimal unitDifference)
    {
        var after = averageCost;
        var stockAdjustment = 0m;
        if (inStock > 0 && onHand > 0)
        {
            after = Math.Max(0, RoundCost(((onHand * averageCost) + (inStock * unitDifference)) / onHand));
            stockAdjustment = Money.Round((after - averageCost) * onHand);
        }

        return new CostRevaluation(averageCost, after, stockAdjustment, Money.Round(quantity * unitDifference) - stockAdjustment);
    }
}

/// <param name="StockAdjustment">Change of the stock value (CUMP after − before) × on hand, rounded to the centime.</param>
/// <param name="Variance">What could not go into the stock value: booked as a purchase price variance.</param>
public readonly record struct CostRevaluation(decimal Before, decimal After, decimal StockAdjustment, decimal Variance);
