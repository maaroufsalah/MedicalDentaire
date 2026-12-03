using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Payments;

namespace MedicalDentaire.Domain.Deliveries;

/// <summary>Who carries the parcels: one of our drivers or an external carrier.</summary>
public enum DeliveryMode { Driver, Carrier }

/// <summary>Delivery window agreed with the customer for the scheduled date.</summary>
public enum TimeSlot { AllDay, Morning, Afternoon, Evening }

/// <summary>
/// ToPrepare (« À préparer ») → Ready (« Prête ») → InTransit (« En cours ») → Delivered / Failed / Returned.
/// A failed shipment is rescheduled (back to Ready) or returned to stock. Cancelled only before departure.
/// </summary>
public enum ShipmentStatus { ToPrepare, Ready, InTransit, Delivered, Failed, Returned, Cancelled }

/// <summary>Carrier reference data. The adapter key picks the integration (« manual » until Phase 2 adds real carrier APIs).</summary>
public sealed class Carrier : ReferenceEntity
{
    public string Name { get; set; } = "";
    public string? Phone { get; set; }

    /// <summary>Tracking link with a <c>{tracking}</c> placeholder, e.g. https://carrier.ma/suivi/{tracking}.</summary>
    public string? TrackingUrlTemplate { get; set; }

    /// <summary>Default delivery fee charged by the carrier per shipment (prefills the shipment).</summary>
    public decimal DefaultFee { get; set; }

    /// <summary>Cash-on-delivery commission: fixed part + percent of the collected amount, never below the minimum.</summary>
    public decimal CodCommissionPercent { get; set; }
    public decimal CodCommissionFixed { get; set; }
    public decimal CodCommissionMin { get; set; }
    public string AdapterKey { get; set; } = "manual";
    public bool IsActive { get; set; } = true;

    /// <summary>Commission the carrier keeps on an amount it collected (0 when nothing was collected).</summary>
    public decimal CodCommission(decimal collected) =>
        collected <= 0 ? 0 : Money.Round(Math.Max(CodCommissionMin, CodCommissionFixed + (collected * CodCommissionPercent / 100m)));

    public string? TrackingUrl(string? tracking) =>
        string.IsNullOrWhiteSpace(TrackingUrlTemplate) || string.IsNullOrWhiteSpace(tracking) ? null : TrackingUrlTemplate.Replace("{tracking}", Uri.EscapeDataString(tracking.Trim()));
}

/// <summary>Tenant delivery settings: the catalogue item used to invoice billable delivery fees.</summary>
public sealed class DeliverySettings : TenantEntity
{
    public Guid? FeeVariantId { get; set; }
}

/// <summary>
/// Expédition: one trip to one customer carrying one or more validated delivery notes. Statuses move only through
/// <see cref="MoveTo"/>, which records the history (who, when, note) and raises <see cref="ShipmentStatusChanged"/>.
/// </summary>
public sealed class Shipment : AggregateRoot
{
    private static readonly Dictionary<ShipmentStatus, ShipmentStatus[]> Flow = new()
    {
        [ShipmentStatus.ToPrepare] = [ShipmentStatus.Ready, ShipmentStatus.Cancelled],
        [ShipmentStatus.Ready] = [ShipmentStatus.InTransit, ShipmentStatus.ToPrepare, ShipmentStatus.Cancelled],
        [ShipmentStatus.InTransit] = [ShipmentStatus.Delivered, ShipmentStatus.Failed],
        [ShipmentStatus.Failed] = [ShipmentStatus.Ready, ShipmentStatus.Returned],
    };

    public string Number { get; set; } = "";
    public Guid CustomerId { get; set; }
    public ShipmentStatus Status { get; private set; } = ShipmentStatus.ToPrepare;
    public DeliveryMode Mode { get; set; }
    public Guid? DriverId { get; set; }
    public Guid? CarrierId { get; set; }
    public string? TrackingNumber { get; set; }

    public string AddressLine1 { get; set; } = "";
    public string? AddressLine2 { get; set; }
    public string City { get; set; } = "";
    public string? PostalCode { get; set; }
    public string? ContactName { get; set; }
    public string? ContactPhone { get; set; }

    public DateOnly ScheduledDate { get; set; }
    public TimeSlot TimeSlot { get; set; }

    /// <summary>Order of the stop in the driver's route for the day (1 = first).</summary>
    public int RouteOrder { get; set; }
    public int Parcels { get; set; } = 1;
    public decimal? WeightKg { get; set; }

    /// <summary>Delivery fee HT. Billable: invoiced to the customer as a service line (D64); otherwise only a cost.</summary>
    public decimal DeliveryFee { get; set; }
    public bool FeeBillable { get; set; }

    /// <summary>Amount the driver or carrier must collect (TTC); 0 = nothing to collect.</summary>
    public decimal CodAmount { get; set; }
    public decimal? CollectedAmount { get; set; }
    public PaymentMethod? CollectedMethod { get; set; }
    public string? CollectedReference { get; set; }

    public string? ReceiverName { get; set; }
    public Guid? SignatureFileId { get; set; }
    public Guid? PhotoFileId { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public string? FailureReason { get; set; }

    /// <summary>Remittance (remise des fonds) holding the collected money, set while a non-cancelled remittance lists it.</summary>
    public Guid? CodRemittanceId { get; set; }
    public string? Notes { get; set; }
    public uint Version { get; set; }

    public List<ShipmentDeliveryNote> DeliveryNotes { get; } = [];
    public List<ShipmentEvent> History { get; } = [];

    /// <summary>Money collected by the driver or carrier and still to be remitted.</summary>
    public decimal ToRemit => CollectedAmount ?? 0;

    public static Shipment Create(string number, Guid customerId, Guid? userId, DateTime at)
    {
        var shipment = new Shipment { Number = number, CustomerId = customerId };
        shipment.History.Add(new ShipmentEvent { ShipmentId = shipment.Id, Status = ShipmentStatus.ToPrepare, At = at, UserId = userId });
        shipment.Raise(new ShipmentCreated(shipment.Id, number, customerId, at));
        return shipment;
    }

    public bool CanMoveTo(ShipmentStatus target) => Flow.TryGetValue(Status, out var targets) && targets.Contains(target);

    /// <summary>Moves to <paramref name="target"/> if the flow allows it, recording who, when and why.</summary>
    public void MoveTo(ShipmentStatus target, Guid? userId, DateTime at, string? note = null)
    {
        Transitions.Ensure(Status, target, Flow);
        if (target == ShipmentStatus.Failed)
        {
            if (string.IsNullOrWhiteSpace(note)) throw new DomainException("FAILURE_REASON_REQUIRED", "A failed delivery needs a reason.");
            FailureReason = note.Trim();
        }

        if (target == ShipmentStatus.InTransit && Mode == DeliveryMode.Driver && DriverId is null) throw new DomainException("DRIVER_REQUIRED", "Assign a driver before departure.");
        if (target == ShipmentStatus.InTransit && Mode == DeliveryMode.Carrier && CarrierId is null) throw new DomainException("CARRIER_REQUIRED", "Choose a carrier before departure.");
        if (target == ShipmentStatus.Delivered) DeliveredAt = at;

        var from = Status;
        Status = target;
        History.Add(new ShipmentEvent { ShipmentId = Id, Status = target, At = at, UserId = userId, Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim() });
        Raise(new ShipmentStatusChanged(Id, Number, CustomerId, from, target, at, TrackingNumber, note));
    }

    /// <summary>Planning fields can change until the parcels leave.</summary>
    public void EnsureEditable()
    {
        if (Status is not (ShipmentStatus.ToPrepare or ShipmentStatus.Ready or ShipmentStatus.Failed))
        {
            throw new DomainException("SHIPMENT_LOCKED", "This shipment can no longer be changed.", new Dictionary<string, object?> { ["status"] = Status.ToString() });
        }
    }
}

public sealed class ShipmentDeliveryNote : TenantEntity
{
    public Guid ShipmentId { get; set; }
    public Guid DeliveryNoteId { get; set; }
}

/// <summary>Timestamped status history line (« historique »).</summary>
public sealed class ShipmentEvent : TenantEntity
{
    public Guid ShipmentId { get; set; }
    public ShipmentStatus Status { get; set; }
    public DateTime At { get; set; }
    public Guid? UserId { get; set; }
    public string? Note { get; set; }
}

public enum CodRemittanceStatus { Draft, Validated, Cancelled }

/// <summary>
/// Remise des fonds: the money a driver hands over (or a carrier transfers) for delivered shipments.
/// Per shipment: expected (collected) vs remitted, carrier fee kept by the carrier, and the difference (écart) with its reason.
/// </summary>
public sealed class CodRemittance : AggregateRoot
{
    public string Number { get; set; } = "";
    public DateOnly DocumentDate { get; set; }
    public DeliveryMode Mode { get; set; }
    public Guid? DriverId { get; set; }
    public Guid? CarrierId { get; set; }
    public CodRemittanceStatus Status { get; private set; } = CodRemittanceStatus.Draft;

    /// <summary>Cash session receiving the cash (driver remittance); none = treasury, per the payment rules.</summary>
    public Guid? CashSessionId { get; set; }

    /// <summary>Transfer or cheque reference of the carrier's remittance.</summary>
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public decimal ExpectedTotal { get; set; }
    public decimal FeesTotal { get; set; }
    public decimal RemittedTotal { get; set; }
    public decimal DifferenceTotal { get; set; }
    public DateTime? ValidatedAt { get; set; }
    public Guid? ValidatedBy { get; set; }
    public uint Version { get; set; }
    public List<CodRemittanceLine> Lines { get; } = [];

    public void Recalculate()
    {
        foreach (var line in Lines) line.Difference = Money.Round(line.Remitted + line.CarrierFee - line.Expected);
        ExpectedTotal = Lines.Sum(l => l.Expected);
        FeesTotal = Lines.Sum(l => l.CarrierFee);
        RemittedTotal = Lines.Sum(l => l.Remitted);
        DifferenceTotal = Lines.Sum(l => l.Difference);
    }

    public void EnsureDraft()
    {
        if (Status != CodRemittanceStatus.Draft) throw new DomainException("DOCUMENT_LOCKED", "This remittance is already validated or cancelled.");
    }

    public void Validate(Guid? userId, DateTime at)
    {
        EnsureDraft();
        if (Lines.Count == 0) throw new DomainException("EMPTY_DOCUMENT", "Add at least one line.");
        Recalculate();
        var unexplained = Lines.FirstOrDefault(l => l.Difference != 0 && string.IsNullOrWhiteSpace(l.DifferenceReason));
        if (unexplained is not null) throw new DomainException("DIFFERENCE_REASON_REQUIRED", "Each difference needs a reason.", new Dictionary<string, object?> { ["shipmentId"] = unexplained.ShipmentId });
        Status = CodRemittanceStatus.Validated;
        ValidatedAt = at;
        ValidatedBy = userId;
        Raise(new CodRemittanceValidated(Id, Number, RemittedTotal, FeesTotal, DifferenceTotal, at));
    }

    public void Cancel()
    {
        EnsureDraft();
        Status = CodRemittanceStatus.Cancelled;
    }
}

public sealed class CodRemittanceLine : TenantEntity
{
    public Guid CodRemittanceId { get; set; }
    public Guid ShipmentId { get; set; }

    /// <summary>Amount declared collected for the shipment.</summary>
    public decimal Expected { get; set; }

    /// <summary>Carrier fee (delivery fee + COD commission) deducted from the remitted money.</summary>
    public decimal CarrierFee { get; set; }
    public decimal Remitted { get; set; }

    /// <summary>Remitted + carrier fee − expected: negative = missing money.</summary>
    public decimal Difference { get; set; }
    public string? DifferenceReason { get; set; }

    /// <summary>Customer payment created at validation (remitted + carrier fee).</summary>
    public Guid? PaymentId { get; set; }
}

public sealed record ShipmentCreated(Guid ShipmentId, string Number, Guid CustomerId, DateTime OccurredAt) : IDomainEvent;

public sealed record ShipmentStatusChanged(Guid ShipmentId, string Number, Guid CustomerId, ShipmentStatus From, ShipmentStatus To, DateTime OccurredAt, string? TrackingNumber, string? Note)
    : IDomainEvent;

public sealed record CodRemittanceValidated(Guid RemittanceId, string Number, decimal Remitted, decimal Fees, decimal Difference, DateTime OccurredAt) : IDomainEvent;
