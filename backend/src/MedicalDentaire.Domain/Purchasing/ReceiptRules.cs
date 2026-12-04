namespace MedicalDentaire.Domain.Purchasing;

/// <summary>
/// Quantities and discrepancies of a goods receipt, judged per purchase order line: an order line received in several
/// lots stores its expectation once (on its first receipt line) and every lot counts against it.
/// </summary>
public static class ReceiptRules
{
    /// <summary>What the receipt expects for an order line (sum of the expectations stored on its lines).</summary>
    public static decimal ExpectedOnOrderLine(IEnumerable<GoodsReceiptLine> lines, Guid orderLineId) =>
        lines.Where(l => l.PurchaseOrderLineId == orderLineId).Sum(l => l.ExpectedQuantity);

    /// <summary>Shown on a line: what remains on its order line once the other lots of that order line are counted.</summary>
    public static decimal ExpectedFor(IReadOnlyCollection<GoodsReceiptLine> lines, GoodsReceiptLine line) =>
        line.PurchaseOrderLineId is not { } pol ? line.ExpectedQuantity
            : Math.Max(0, ExpectedOnOrderLine(lines, pol) - lines.Where(l => l.PurchaseOrderLineId == pol && l.Id != line.Id).Sum(l => l.ReceivedQuantity));

    /// <summary>
    /// Sets the derived discrepancy of each line at validation. An under-delivery is not a discrepancy: the remainder
    /// stays due on the order (backorder). Missing / damaged / non-compliant are only what the user declared and are
    /// kept; excess alone is derived, when the order line receives more than it expected (or the product was not ordered).
    /// </summary>
    public static void ClassifyDiscrepancies(IReadOnlyCollection<GoodsReceiptLine> lines)
    {
        foreach (var l in lines)
        {
            if (l.DiscrepancyType is DiscrepancyType.Missing or DiscrepancyType.Damaged or DiscrepancyType.NonCompliant) continue;
            var over = l.PurchaseOrderLineId is { } pol
                ? lines.Where(x => x.PurchaseOrderLineId == pol).Sum(x => x.ReceivedQuantity) > ExpectedOnOrderLine(lines, pol)
                : l.ReceivedQuantity > l.ExpectedQuantity;
            l.DiscrepancyType = over && l.ReceivedQuantity > 0 ? DiscrepancyType.Excess : DiscrepancyType.None;
        }
    }
}
