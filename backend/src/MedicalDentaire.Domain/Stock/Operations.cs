using MedicalDentaire.Domain.Common;

namespace MedicalDentaire.Domain.Stock;

public enum OperationStatus { Draft, Validated, Cancelled }

/// <summary>Manual correction of stock with a mandatory reason (breakage, found goods, expiry write-off...).</summary>
public sealed class StockAdjustment : TenantEntity
{
    public string Number { get; set; } = "";
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public DateOnly Date { get; set; }
    public string Reason { get; set; } = "";
    public OperationStatus Status { get; set; } = OperationStatus.Draft;
    public DateTime? ValidatedAt { get; set; }
    public Guid? ValidatedBy { get; set; }
    public uint Version { get; set; }
    public List<StockAdjustmentLine> Lines { get; } = [];
}

public sealed class StockAdjustmentLine : TenantEntity
{
    public Guid AdjustmentId { get; set; }
    public Guid VariantId { get; set; }
    public Guid LocationId { get; set; }
    public string? LotNumber { get; set; }
    public DateOnly? ExpiryDate { get; set; }

    /// <summary>Signed: positive adds stock, negative removes it.</summary>
    public decimal Quantity { get; set; }
    public List<string> Serials { get; set; } = [];
}

public sealed class StockTransfer : TenantEntity
{
    public string Number { get; set; } = "";
    public Guid FromWarehouseId { get; set; }
    public Guid ToWarehouseId { get; set; }
    public DateOnly Date { get; set; }
    public string? Notes { get; set; }
    public OperationStatus Status { get; set; } = OperationStatus.Draft;
    public DateTime? ValidatedAt { get; set; }
    public uint Version { get; set; }
    public List<StockTransferLine> Lines { get; } = [];
}

public sealed class StockTransferLine : TenantEntity
{
    public Guid TransferId { get; set; }
    public Guid VariantId { get; set; }
    public Guid FromLocationId { get; set; }
    public Guid ToLocationId { get; set; }
    public Guid? LotId { get; set; }
    public decimal Quantity { get; set; }
    public List<string> Serials { get; set; } = [];
}

public enum CountScope { Full, Partial }

public enum CountStatus { Open, Validated, Cancelled }

/// <summary>
/// Physical inventory. The book quantities are captured when the count opens (lines to count) and
/// refreshed at validation, so movements posted during the count are not counted twice; counted
/// quantities come from scans. Validation posts the differences as gain/loss movements. A full count also zeroes
/// what was expected but not found; a partial (cycle) count only touches what was counted.
/// </summary>
public sealed class InventoryCount : TenantEntity
{
    public string Number { get; set; } = "";
    public Guid WarehouseId { get; set; }
    public Warehouse? Warehouse { get; set; }
    public CountScope Scope { get; set; }
    public CountStatus Status { get; set; } = CountStatus.Open;
    public DateTime OpenedAt { get; set; }
    public DateTime? ValidatedAt { get; set; }
    public string? Notes { get; set; }
    public uint Version { get; set; }
    public List<InventoryCountLine> Lines { get; } = [];
}

public sealed class InventoryCountLine : TenantEntity
{
    public Guid CountId { get; set; }
    public Guid VariantId { get; set; }
    public Guid LocationId { get; set; }
    public Guid? LotId { get; set; }
    public string? LotNumber { get; set; }
    public DateOnly? ExpiryDate { get; set; }
    public decimal ExpectedQty { get; set; }
    public decimal? CountedQty { get; set; }
}
