using MedicalDentaire.Domain.Catalog;
using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Stock;

public sealed class Warehouse : ReferenceEntity
{
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Address { get; set; }
    public bool IsDefault { get; set; }
    public List<Location> Locations { get; } = [];
}

public enum LocationKind { Storage, Receiving, Quarantine, Shipping }

/// <summary>A place inside a warehouse (shelf, bin, dock). Its Code-128 label is scanned during put-away and picking.</summary>
public sealed class Location : ReferenceEntity
{
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public string Code { get; set; } = "";
    public string? Name { get; set; }
    public LocationKind Kind { get; set; } = LocationKind.Storage;
    public bool IsDefault { get; set; }
}

public enum LotStatus { Active, Blocked }

public sealed class Lot : TenantEntity
{
    public Guid VariantId { get; set; }
    public ProductVariant? Variant { get; set; }
    public string LotNumber { get; set; } = "";
    public DateOnly? ExpiryDate { get; set; }
    public LotStatus Status { get; set; } = LotStatus.Active;

    public bool IsExpired(DateOnly today) => ExpiryDate is { } e && e < today;
}

public enum SerialStatus { InStock, Reserved, Delivered, Returned, Scrapped }

public sealed class SerialNumber : TenantEntity
{
    public Guid VariantId { get; set; }
    public Guid? LotId { get; set; }
    public string Serial { get; set; } = "";
    public SerialStatus Status { get; set; } = SerialStatus.InStock;
    public Guid? LocationId { get; set; }
}

public enum MovementType
{
    Receipt,
    Delivery,
    PosSale,
    Transfer,
    AdjustmentIn,
    AdjustmentOut,
    InventoryGain,
    InventoryLoss,
    SupplierReturn,
    CustomerReturn,
}

/// <summary>
/// One line of the stock journal. Immutable (the database rejects UPDATE and DELETE): stock is the sum
/// of movements, and a mistake is corrected by an opposite movement, never by editing history.
/// Exit = From only, entry = To only, transfer = both.
/// </summary>
public sealed class StockMovement : Entity, ITenantOwned
{
    public Guid TenantId { get; set; }
    public Guid VariantId { get; set; }
    public Guid? LotId { get; set; }
    public Guid? SerialNumberId { get; set; }
    public Guid? FromLocationId { get; set; }
    public Guid? ToLocationId { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitCost { get; set; }
    public MovementType Type { get; set; }
    public string SourceDocumentType { get; set; } = "";
    public Guid SourceDocumentId { get; set; }
    public Guid? SourceLineId { get; set; }

    /// <summary>Printed number of the source document, kept for the journal and lot recall.</summary>
    public string? SourceDocumentNumber { get; set; }

    /// <summary>Customer or supplier on the other side (recall: "who received this lot").</summary>
    public Guid? PartnerId { get; set; }
    public string? PartnerName { get; set; }
    public string? Reason { get; set; }
    public DateTime OccurredAt { get; set; }
    public Guid? UserId { get; set; }
}

/// <summary>
/// Current quantity per variant / location / lot, updated in the same transaction as each movement
/// (rows are locked first), so reads are instant and always consistent with the journal.
/// </summary>
public sealed class StockLevel : Entity, ITenantOwned
{
    public Guid TenantId { get; set; }
    public Guid VariantId { get; set; }
    public Guid LocationId { get; set; }
    public Guid? LotId { get; set; }
    public decimal OnHand { get; set; }
    public decimal Reserved { get; set; }
    public DateTime UpdatedAt { get; set; }
    public decimal Available => OnHand - Reserved;

    /// <summary>An exit may only take free stock: what is reserved for an order is not available to anyone else.</summary>
    public bool CanIssue(decimal quantity) => quantity <= Available;

    public void Receive(decimal quantity)
    {
        if (quantity < 0) throw new DomainException("NEGATIVE_QUANTITY", "Stock lines carry positive quantities; the direction comes from the locations.");
        OnHand += quantity;
    }

    public void Issue(decimal quantity)
    {
        if (quantity < 0) throw new DomainException("NEGATIVE_QUANTITY", "Stock lines carry positive quantities; the direction comes from the locations.");
        if (!CanIssue(quantity)) throw new DomainException("INSUFFICIENT_STOCK", $"Not enough stock: available {Available:0.###}, requested {quantity:0.###}.");
        OnHand -= quantity;
    }

    /// <summary>Reserves up to <paramref name="wanted"/> of the free stock; returns what was reserved (0 when nothing is free).</summary>
    public decimal Reserve(decimal wanted)
    {
        var take = Math.Min(Available, wanted);
        if (take <= 0) return 0;
        Reserved += take;
        return take;
    }

    /// <summary>Gives back reserved units (consumed by an exit or released); never below zero.</summary>
    public void Release(decimal quantity) => Reserved -= Math.Max(0, Math.Min(quantity, Reserved));
}

public enum ReservationStatus { Active, Consumed, Released }

/// <summary>Quantity held for a sales order line on a given stock level (FEFO allocation at confirmation).</summary>
public sealed class StockReservation : TenantEntity
{
    public Guid StockLevelId { get; set; }
    public Guid VariantId { get; set; }
    public Guid WarehouseId { get; set; }
    public Guid SalesOrderLineId { get; set; }
    public decimal Quantity { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Active;
}
