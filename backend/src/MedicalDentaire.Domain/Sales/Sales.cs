using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Partners;

namespace MedicalDentaire.Domain.Sales;

public enum QuoteStatus { Draft, Sent, Accepted, Rejected, Expired, Converted }

public sealed class Quote : PricedDocument
{
    private static readonly Dictionary<QuoteStatus, QuoteStatus[]> Flow = new()
    {
        [QuoteStatus.Draft] = [QuoteStatus.Sent, QuoteStatus.Accepted, QuoteStatus.Rejected],
        [QuoteStatus.Sent] = [QuoteStatus.Accepted, QuoteStatus.Rejected, QuoteStatus.Expired, QuoteStatus.Draft],
        [QuoteStatus.Accepted] = [QuoteStatus.Converted],
    };

    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public DateOnly? ValidUntil { get; set; }
    public QuoteStatus Status { get; set; } = QuoteStatus.Draft;
    public List<QuoteLine> Lines { get; } = [];

    public void Recalculate() => SumLines(Lines);

    /// <summary>
    /// A sent quote is expired once its validity date is past: computed, never stored by a job, so it is
    /// always exact. Extending the validity date makes it valid again.
    /// </summary>
    public bool IsExpired(DateOnly today) => Status == QuoteStatus.Expired || (Status == QuoteStatus.Sent && ValidUntil < today);

    public QuoteStatus EffectiveStatus(DateOnly today) => IsExpired(today) ? QuoteStatus.Expired : Status;

    public void MoveTo(QuoteStatus target)
    {
        if (target != Status) Transitions.Ensure(Status, target, Flow);
        Status = target;
    }
}

public sealed class QuoteLine : PricedLine
{
    public Guid QuoteId { get; set; }
}

public enum SalesChannel { Direct, Pos, WooCommerce }

/// <summary>Closed: a partly delivered order settled ("soldée"): the undelivered rest is given up, its reservations released.</summary>
public enum SalesOrderStatus { Draft, Confirmed, PartiallyDelivered, Delivered, Invoiced, Cancelled, Closed }

/// <summary>Customer order. Confirmation reserves stock (FEFO); cancellation or closing releases it.</summary>
public sealed class SalesOrder : PricedDocument
{
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public Guid? QuoteId { get; set; }
    public Guid WarehouseId { get; set; }
    public SalesChannel Channel { get; set; } = SalesChannel.Direct;
    public Guid? PriceListId { get; set; }
    public string? ExternalReference { get; set; }

    /// <summary>Counter sale: what the customer handed over (all methods), so a reprinted ticket shows the change.</summary>
    public decimal? AmountReceived { get; set; }
    public SalesOrderStatus Status { get; set; } = SalesOrderStatus.Draft;

    /// <summary>Reason given when the order was confirmed beyond the customer's credit limit; it also covers its deliveries and invoices.</summary>
    public string? CreditOverrideReason { get; set; }
    public List<SalesOrderLine> Lines { get; } = [];

    public void Recalculate() => SumLines(Lines);

    public void RefreshStatus()
    {
        // A closed order keeps its status: invoicing what was delivered afterwards does not reopen it.
        if (Status is SalesOrderStatus.Draft or SalesOrderStatus.Cancelled or SalesOrderStatus.Closed) return;
        var delivered = Lines.All(l => l.DeliveredQuantity >= l.Quantity);
        var any = Lines.Any(l => l.DeliveredQuantity > 0);
        var invoiced = delivered && Lines.All(l => l.InvoicedQuantity >= l.Quantity);
        Status = invoiced ? SalesOrderStatus.Invoiced : delivered ? SalesOrderStatus.Delivered : any ? SalesOrderStatus.PartiallyDelivered : SalesOrderStatus.Confirmed;
    }
}

public sealed class SalesOrderLine : PricedLine
{
    public Guid SalesOrderId { get; set; }
    public Guid? QuoteLineId { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal DeliveredQuantity { get; set; }
    public decimal InvoicedQuantity { get; set; }
}

/// <summary>Returned: the goods came back from a failed shipment (stock re-entered, not invoiceable any more).</summary>
public enum DeliveryStatus { Draft, Validated, Cancelled, Returned }

/// <summary>Delivery note. Each line records the lot and serials that physically left (recall traceability).</summary>
public sealed class DeliveryNote : TenantEntity
{
    public string Number { get; set; } = "";
    public Guid SalesOrderId { get; set; }
    public SalesOrder? SalesOrder { get; set; }
    public Guid CustomerId { get; set; }
    public Guid WarehouseId { get; set; }
    public DateOnly DeliveryDate { get; set; }
    public DeliveryStatus Status { get; set; } = DeliveryStatus.Draft;
    public string? Notes { get; set; }
    public DateTime? ValidatedAt { get; set; }
    public uint Version { get; set; }
    public List<DeliveryNoteLine> Lines { get; } = [];
}

public sealed class DeliveryNoteLine : TenantEntity
{
    public Guid DeliveryNoteId { get; set; }
    public Guid SalesOrderLineId { get; set; }
    public Guid VariantId { get; set; }
    public decimal Quantity { get; set; }

    /// <summary>Quantity confirmed by scanning during picking (informative check before validation).</summary>
    public decimal PickedQuantity { get; set; }
    public Guid LocationId { get; set; }
    public Guid? LotId { get; set; }
    public List<string> Serials { get; set; } = [];
    public decimal InvoicedQuantity { get; set; }
}

public enum InvoiceStatus { Draft, Issued, PartiallyPaid, Paid, Cancelled }

/// <summary>
/// A counter sale is recorded as a ticket (own number sequence, not a legal invoice) or as an invoice. Both are the
/// same sales document for VAT, accounting, payments and credit notes; a ticket can later become an invoice.
/// </summary>
public enum InvoiceKind { Invoice, Ticket }

/// <summary>
/// Customer invoice. The legal number is assigned when it is issued (gapless sequence), and an issued
/// invoice is immutable: it is corrected by a credit note. Fields for the DGI e-invoice are kept ready.
/// </summary>
public sealed class Invoice : PricedDocument
{
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public Guid? SalesOrderId { get; set; }
    public DateOnly? DueDate { get; set; }
    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;
    public decimal PaidAmount { get; set; }
    public decimal CreditedAmount { get; set; }
    public DateTime? IssuedAt { get; set; }
    public Guid Uuid { get; set; } = Guid.NewGuid();
    public string? DgiStatus { get; set; }
    public string? DgiReference { get; set; }
    public InvoiceKind Kind { get; set; } = InvoiceKind.Invoice;

    /// <summary>Number the document had as a ticket, kept when it is converted into an invoice (printed as its reference).</summary>
    public string? TicketNumber { get; set; }
    public DateTime? ConvertedAt { get; set; }
    public List<InvoiceLine> Lines { get; } = [];

    public decimal Balance => TotalTtc - PaidAmount - CreditedAmount;

    public void Recalculate() => SumLines(Lines);

    public void RefreshPaymentStatus()
    {
        if (Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled) return;
        Status = Balance <= 0 ? InvoiceStatus.Paid : PaidAmount + CreditedAmount > 0 ? InvoiceStatus.PartiallyPaid : InvoiceStatus.Issued;
    }
}

public sealed class InvoiceLine : PricedLine
{
    public Guid InvoiceId { get; set; }
    public Guid? DeliveryNoteLineId { get; set; }
    public Guid? SalesOrderLineId { get; set; }

    /// <summary>Billable delivery fee of this shipment (service line, D64).</summary>
    public Guid? ShipmentId { get; set; }
    public decimal CreditedQuantity { get; set; }
}

public enum CreditNoteStatus { Draft, Issued, Cancelled }

public sealed class CreditNote : PricedDocument
{
    public Guid CustomerId { get; set; }
    public Customer? Customer { get; set; }
    public Guid InvoiceId { get; set; }
    public string Reason { get; set; } = "";

    /// <summary>Returned goods go back into stock (customer return movement) when true.</summary>
    public bool Restock { get; set; }
    public Guid? WarehouseId { get; set; }
    public CreditNoteStatus Status { get; set; } = CreditNoteStatus.Draft;
    public DateTime? IssuedAt { get; set; }

    /// <summary>Part applied to invoices (its own invoice at issue, later ones through "Affecter").</summary>
    public decimal AllocatedAmount { get; set; }

    /// <summary>Part paid back to the customer (outgoing customer payments allocated to this credit note).</summary>
    public decimal RefundedAmount { get; set; }

    /// <summary>Customer credit still usable: allocated to a later invoice or refunded.</summary>
    public decimal Available => TotalTtc - AllocatedAmount - RefundedAmount;
    public List<CreditNoteLine> Lines { get; } = [];

    public void Recalculate() => SumLines(Lines);

    /// <summary>
    /// Totals capped by what each invoice line has left to credit (<see cref="CreditNoteRules.CreditedAmounts"/>): the sum
    /// of the credit notes of an invoice line never exceeds the line, even by a centime. Lines of the same invoice line
    /// in this credit note follow each other.
    /// </summary>
    public void Recalculate(IReadOnlyDictionary<Guid, CreditBase> invoiceLines)
    {
        var running = new Dictionary<Guid, CreditBase>(invoiceLines);
        foreach (var line in Lines)
        {
            line.Recompute();
            if (!running.TryGetValue(line.InvoiceLineId, out var source)) continue;
            var amounts = CreditNoteRules.CreditedAmounts(new LineAmounts(line.TotalHt, line.TotalTax, line.TotalTtc), line.Quantity, source);
            (line.TotalHt, line.TotalTax, line.TotalTtc) = (amounts.TotalHt, amounts.TotalTax, amounts.TotalTtc);
            running[line.InvoiceLineId] = source with
            {
                CreditedQuantity = source.CreditedQuantity + line.Quantity,
                Credited = new LineAmounts(source.Credited.TotalHt + amounts.TotalHt, source.Credited.TotalTax + amounts.TotalTax, source.Credited.TotalTtc + amounts.TotalTtc),
            };
        }

        (TotalHt, TotalTax, TotalTtc) = DocumentTotals.Sum(Lines.Select(l => new LineAmounts(l.TotalHt, l.TotalTax, l.TotalTtc)));
    }
}

public sealed class CreditNoteLine : PricedLine
{
    public Guid CreditNoteId { get; set; }
    public Guid InvoiceLineId { get; set; }
    public Guid? LotId { get; set; }
    public List<string> Serials { get; set; } = [];
}

/// <summary>Amount of a customer credit note applied to an invoice (reduces its balance).</summary>
public sealed class CreditNoteAllocation : TenantEntity
{
    public Guid CreditNoteId { get; set; }
    public Guid InvoiceId { get; set; }
    public decimal Amount { get; set; }
    public DateOnly AllocationDate { get; set; }
}
