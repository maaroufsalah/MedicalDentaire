using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Partners;

namespace MedicalDentaire.Domain.Purchasing;

public enum PurchaseOrderStatus { Draft, Confirmed, PartiallyReceived, Received, Closed, Cancelled }

public sealed class PurchaseOrder : PricedDocument
{
    private static readonly Dictionary<PurchaseOrderStatus, PurchaseOrderStatus[]> Flow = new()
    {
        [PurchaseOrderStatus.Draft] = [PurchaseOrderStatus.Confirmed, PurchaseOrderStatus.Cancelled],
        [PurchaseOrderStatus.Confirmed] = [PurchaseOrderStatus.PartiallyReceived, PurchaseOrderStatus.Received, PurchaseOrderStatus.Cancelled, PurchaseOrderStatus.Closed],
        [PurchaseOrderStatus.PartiallyReceived] = [PurchaseOrderStatus.Received, PurchaseOrderStatus.Closed],
        [PurchaseOrderStatus.Received] = [PurchaseOrderStatus.Closed],
    };

    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public Guid WarehouseId { get; set; }
    public DateOnly? ExpectedDate { get; set; }
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public List<PurchaseOrderLine> Lines { get; } = [];

    public void Recalculate() => SumLines(Lines);

    public void MoveTo(PurchaseOrderStatus target)
    {
        if (target == Status) return;
        Transitions.Ensure(Status, target, Flow);
        Status = target;
    }

    /// <summary>Status after a receipt: received when every line is fully received.</summary>
    public void RefreshReceiptStatus()
    {
        if (Status is not (PurchaseOrderStatus.Confirmed or PurchaseOrderStatus.PartiallyReceived)) return;
        var all = Lines.All(l => l.ReceivedQuantity >= l.Quantity);
        var any = Lines.Any(l => l.ReceivedQuantity > 0);
        MoveTo(all ? PurchaseOrderStatus.Received : any ? PurchaseOrderStatus.PartiallyReceived : Status);
    }
}

public sealed class PurchaseOrderLine : PricedLine
{
    public Guid PurchaseOrderId { get; set; }
    public decimal ReceivedQuantity { get; set; }
    public decimal Remaining => Math.Max(0, Quantity - ReceivedQuantity);
}

public enum ReceiptStatus { Draft, Validated, Cancelled }

public enum DiscrepancyType { None, Missing, Excess, Damaged, NonCompliant }

/// <summary>
/// Goods receipt, filled by scanning. One line per (order line, lot). Validation posts the accepted
/// quantities to stock, updates the weighted average cost and the purchase order status.
/// Without a purchase order it requires a dedicated permission and is flagged.
/// </summary>
public sealed class GoodsReceipt : TenantEntity
{
    public string Number { get; set; } = "";
    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid? PurchaseOrderId { get; set; }
    public PurchaseOrder? PurchaseOrder { get; set; }
    public ReceiptStatus Status { get; set; } = ReceiptStatus.Draft;
    public DateOnly ReceiptDate { get; set; }
    public string? SupplierDeliveryRef { get; set; }
    public string? Notes { get; set; }
    public DateTime? ValidatedAt { get; set; }
    public Guid? ValidatedBy { get; set; }
    public uint Version { get; set; }
    public List<GoodsReceiptLine> Lines { get; } = [];

    public bool WithoutOrder => PurchaseOrderId is null;
}

public sealed class GoodsReceiptLine : TenantEntity
{
    public Guid GoodsReceiptId { get; set; }
    public Guid? PurchaseOrderLineId { get; set; }
    public Guid VariantId { get; set; }
    public decimal ExpectedQuantity { get; set; }
    public decimal ReceivedQuantity { get; set; }

    /// <summary>Damaged or non-compliant units: received but not put into stock.</summary>
    public decimal RejectedQuantity { get; set; }
    public decimal AcceptedQuantity => Math.Max(0, ReceivedQuantity - RejectedQuantity);
    public string? LotNumber { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public Guid? LotId { get; set; }
    public Guid LocationId { get; set; }
    public decimal UnitCost { get; set; }
    public DiscrepancyType DiscrepancyType { get; set; }
    public string? DiscrepancyReason { get; set; }
    public Guid? PhotoFileId { get; set; }
    public List<string> Serials { get; set; } = [];
    public decimal InvoicedQuantity { get; set; }
    public decimal ReturnedQuantity { get; set; }
}

/// <summary>Link created at validation between a receipt line and the serial numbers it brought in.</summary>
public sealed class GoodsReceiptLineSerial : ITenantOwned
{
    public Guid GoodsReceiptLineId { get; set; }
    public Guid SerialNumberId { get; set; }
    public Guid TenantId { get; set; }
}

public enum SupplierInvoiceStatus { Draft, Validated, PartiallyPaid, Paid, Cancelled }

public sealed class SupplierInvoice : PricedDocument
{
    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public string? SupplierReference { get; set; }
    public DateOnly? DueDate { get; set; }
    public SupplierInvoiceStatus Status { get; set; } = SupplierInvoiceStatus.Draft;
    public decimal PaidAmount { get; set; }

    /// <summary>Part settled by supplier credit notes (avoirs fournisseur) allocated to this invoice.</summary>
    public decimal CreditedAmount { get; set; }
    public decimal Balance => TotalTtc - PaidAmount - CreditedAmount;
    public List<SupplierInvoiceLine> Lines { get; } = [];

    public void Recalculate() => SumLines(Lines);

    public void ApplyPayment(decimal amount)
    {
        PaidAmount += amount;
        RefreshStatus();
    }

    public void ApplyCredit(decimal amount)
    {
        CreditedAmount += amount;
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        if (Status is SupplierInvoiceStatus.Draft or SupplierInvoiceStatus.Cancelled) return;
        Status = Balance <= 0 ? SupplierInvoiceStatus.Paid : PaidAmount + CreditedAmount > 0 ? SupplierInvoiceStatus.PartiallyPaid : SupplierInvoiceStatus.Validated;
    }
}

public sealed class SupplierInvoiceLine : PricedLine
{
    public Guid SupplierInvoiceId { get; set; }
    public Guid? GoodsReceiptLineId { get; set; }
}

public sealed class SupplierReturn : TenantEntity
{
    public string Number { get; set; } = "";
    public Guid GoodsReceiptId { get; set; }
    public Guid SupplierId { get; set; }
    public DateOnly ReturnDate { get; set; }
    public string Reason { get; set; } = "";
    public ReceiptStatus Status { get; set; } = ReceiptStatus.Draft;
    public uint Version { get; set; }
    public List<SupplierReturnLine> Lines { get; } = [];
}

public sealed class SupplierReturnLine : TenantEntity
{
    public Guid SupplierReturnId { get; set; }
    public Guid GoodsReceiptLineId { get; set; }
    public decimal Quantity { get; set; }
    public List<string> Serials { get; set; } = [];
}

public enum SupplierCreditNoteType { Return, Discount }

public enum SupplierCreditNoteStatus { Draft, Validated, Cancelled }

/// <summary>
/// Supplier credit note (avoir fournisseur). "Return": goods sent back, the stock exit is the linked supplier
/// return. "Discount": a price reduction without stock movement; it lowers the cost of what is still in stock
/// (CUMP) and books the rest as a purchase price variance. Its amount is allocated to supplier invoices.
/// </summary>
public sealed class SupplierCreditNote : PricedDocument
{
    public Guid SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public SupplierCreditNoteType Type { get; set; }
    public SupplierCreditNoteStatus Status { get; set; } = SupplierCreditNoteStatus.Draft;
    public string? SupplierReference { get; set; }
    public string Reason { get; set; } = "";
    public Guid? SupplierInvoiceId { get; set; }
    public Guid? SupplierReturnId { get; set; }
    public DateTime? ValidatedAt { get; set; }

    /// <summary>Part allocated to supplier invoices; the rest stays available on the supplier account.</summary>
    public decimal AllocatedAmount { get; set; }
    public decimal Available => TotalTtc - AllocatedAmount;
    public List<SupplierCreditNoteLine> Lines { get; } = [];

    public void Recalculate() => SumLines(Lines);
}

public sealed class SupplierCreditNoteLine : PricedLine
{
    public Guid SupplierCreditNoteId { get; set; }
    public Guid? GoodsReceiptLineId { get; set; }
}

/// <summary>Amount of a supplier credit note applied to a supplier invoice (reduces its balance).</summary>
public sealed class SupplierCreditAllocation : TenantEntity
{
    public Guid SupplierCreditNoteId { get; set; }
    public Guid SupplierInvoiceId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly AllocationDate { get; set; }
}

/// <summary>
/// Purchase price variance (écart de prix d'achat): a cost change known after the receipt (supplier invoice at another
/// price, discount credit note). The part of the receipt still in stock moves the CUMP (<see cref="StockAdjustment"/>);
/// the part already sold or consumed cannot be revalued and is booked here (<see cref="Amount"/>, + = extra cost, − = gain).
/// </summary>
public sealed class PurchasePriceVariance : TenantEntity
{
    public Guid VariantId { get; set; }
    public Guid? GoodsReceiptId { get; set; }
    public Guid? GoodsReceiptLineId { get; set; }
    public Guid? SupplierInvoiceId { get; set; }
    public Guid? SupplierCreditNoteId { get; set; }
    public DateOnly VarianceDate { get; set; }

    /// <summary>Quantity whose cost changed (invoiced or credited).</summary>
    public decimal Quantity { get; set; }

    /// <summary>Part of <see cref="Quantity"/> considered still in stock (revalued through the CUMP).</summary>
    public decimal StockQuantity { get; set; }
    public decimal UnitDifference { get; set; }
    public decimal StockAdjustment { get; set; }
    public decimal Amount { get; set; }
    public decimal AverageCostBefore { get; set; }
    public decimal AverageCostAfter { get; set; }
}
