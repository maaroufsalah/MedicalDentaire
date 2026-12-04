using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Payments;

public enum PaymentDirection { In, Out }

public enum PaymentMethod { Cash, Transfer, Cheque, Card, CashOnDelivery }

public enum PaymentStatus { Validated, Cancelled }

/// <summary>Money received from a customer (In) or paid to a supplier (Out), allocated to invoices; a customer refund is Out, allocated to a credit note.</summary>
public sealed class Payment : TenantEntity
{
    public string Number { get; set; } = "";
    public PaymentDirection Direction { get; set; }
    public Guid? CustomerId { get; set; }
    public Guid? SupplierId { get; set; }
    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }
    public DateOnly PaymentDate { get; set; }
    public string? Reference { get; set; }
    public DateOnly? ChequeDueDate { get; set; }
    public Guid? CashSessionId { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Validated;
    public string? Notes { get; set; }

    /// <summary>
    /// Droit de timbre of a cash collection, kept apart from <see cref="Amount"/> (which is what is allocated to invoices).
    /// <see cref="StampDutyChargedToCustomer"/>: paid by the customer on top (the drawer receives Amount + StampDuty) or borne by the company.
    /// </summary>
    public decimal StampDuty { get; set; }
    public bool StampDutyChargedToCustomer { get; set; }

    /// <summary>Cash that actually moved: the amount plus the duty when the customer paid it on top.</summary>
    public decimal CashTotal => Amount + (StampDutyChargedToCustomer ? StampDuty : 0);
    public uint Version { get; set; }
    public List<PaymentAllocation> Allocations { get; } = [];

    public decimal Unallocated => Amount - Allocations.Sum(a => a.Amount);
}

public sealed class PaymentAllocation : TenantEntity
{
    public Guid PaymentId { get; set; }
    public Guid? InvoiceId { get; set; }
    public Guid? SupplierInvoiceId { get; set; }

    /// <summary>Customer refund: the outgoing payment pays back this credit note.</summary>
    public Guid? CreditNoteId { get; set; }
    public decimal Amount { get; set; }
}

public sealed class CashRegister : ReferenceEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public Guid WarehouseId { get; set; }
    public bool IsActive { get; set; } = true;
}

public enum CashSessionStatus { Open, Closed }

/// <summary>
/// A cash drawer from opening to closing. Expected cash = opening float + cash movements; the
/// counted amount entered at closing gives the difference, kept for the record.
/// </summary>
public sealed class CashSession : TenantEntity
{
    public string Number { get; set; } = "";
    public Guid CashRegisterId { get; set; }
    public CashRegister? CashRegister { get; set; }
    public Guid OpenedBy { get; set; }
    public DateTime OpenedAt { get; set; }
    public decimal OpeningFloat { get; set; }
    public Guid? ClosedBy { get; set; }
    public DateTime? ClosedAt { get; set; }
    public decimal ExpectedAmount { get; set; }
    public decimal? CountedAmount { get; set; }
    public decimal? Difference { get; set; }
    public CashSessionStatus Status { get; set; } = CashSessionStatus.Open;
    public string? Notes { get; set; }
    public uint Version { get; set; }
    public List<CashMovement> Movements { get; } = [];
}

public enum CashMovementType { Sale, Collection, Expense, CashIn, CashOut, Refund }

public sealed class CashMovement : TenantEntity
{
    public Guid CashSessionId { get; set; }
    public CashMovementType Type { get; set; }

    /// <summary>Signed: positive into the drawer, negative out of it.</summary>
    public decimal Amount { get; set; }
    public Guid? PaymentId { get; set; }
    public string? Reason { get; set; }
    public DateTime At { get; set; }
    public Guid? UserId { get; set; }
}

public enum TicketWidth { Mm80, Mm58 }

/// <summary>
/// Per-tenant settings of the store POS (one row per tenant, defaults while none is saved). Nothing here is
/// sector-specific: payment modes, quick cash amounts, categories on the grid and the receipt layout.
/// </summary>
public sealed class PosSettings : TenantEntity
{
    /// <summary>Payment modes offered at the till, in display order (names of <see cref="PaymentMethod"/>).</summary>
    public List<string> PaymentMethods { get; set; } = [nameof(PaymentMethod.Cash), nameof(PaymentMethod.Card), nameof(PaymentMethod.Cheque), nameof(PaymentMethod.Transfer)];

    /// <summary>Quick cash amounts on the payment screen, in the tenant currency.</summary>
    public List<decimal> QuickAmounts { get; set; } = [100m, 200m, 500m];

    /// <summary>Categories shown as tabs on the product grid; empty = every category.</summary>
    public List<Guid> CategoryIds { get; set; } = [];

    public bool AutoPrint { get; set; } = true;
    public TicketWidth TicketWidth { get; set; } = TicketWidth.Mm80;
    public string? TicketFooter { get; set; }
    public uint Version { get; set; }
}
