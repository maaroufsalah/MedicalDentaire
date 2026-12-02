using MedicalDentaire.Domain.Catalog;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MedicalDentaire.Infrastructure.Persistence.Configurations;

internal sealed class WarehouseConfiguration : IEntityTypeConfiguration<Warehouse>
{
    public void Configure(EntityTypeBuilder<Warehouse> b)
    {
        b.Property(x => x.Code).HasMaxLength(20);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("is_deleted = false");
        b.HasMany(x => x.Locations).WithOne(x => x.Warehouse).HasForeignKey(x => x.WarehouseId);
    }
}

internal sealed class LocationConfiguration : IEntityTypeConfiguration<Location>
{
    public void Configure(EntityTypeBuilder<Location> b)
    {
        b.Property(x => x.Code).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.WarehouseId, x.Code }).IsUnique().HasFilter("is_deleted = false");
    }
}

internal sealed class LotConfiguration : IEntityTypeConfiguration<Lot>
{
    public void Configure(EntityTypeBuilder<Lot> b)
    {
        b.Property(x => x.LotNumber).HasMaxLength(64);
        b.HasOne(x => x.Variant).WithMany().HasForeignKey(x => x.VariantId);
        b.HasIndex(x => new { x.TenantId, x.VariantId, x.LotNumber }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.ExpiryDate });
        b.HasIndex(x => new { x.TenantId, x.LotNumber });
    }
}

internal sealed class SerialNumberConfiguration : IEntityTypeConfiguration<SerialNumber>
{
    public void Configure(EntityTypeBuilder<SerialNumber> b)
    {
        b.Property(x => x.Serial).HasMaxLength(64);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.VariantId);
        b.HasOne<Lot>().WithMany().HasForeignKey(x => x.LotId);
        b.HasOne<Location>().WithMany().HasForeignKey(x => x.LocationId);
        b.HasIndex(x => new { x.TenantId, x.VariantId, x.Serial }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Serial });
    }
}

internal sealed class StockMovementConfiguration : IEntityTypeConfiguration<StockMovement>
{
    public void Configure(EntityTypeBuilder<StockMovement> b)
    {
        b.Property(x => x.SourceDocumentType).HasMaxLength(40);
        b.Property(x => x.SourceDocumentNumber).HasMaxLength(40);
        b.Property(x => x.PartnerName).HasMaxLength(200);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.VariantId);
        b.HasOne<Lot>().WithMany().HasForeignKey(x => x.LotId);
        b.HasOne<SerialNumber>().WithMany().HasForeignKey(x => x.SerialNumberId);
        b.HasOne<Location>().WithMany().HasForeignKey(x => x.FromLocationId);
        b.HasOne<Location>().WithMany().HasForeignKey(x => x.ToLocationId);
        b.HasIndex(x => new { x.TenantId, x.VariantId, x.OccurredAt });
        b.HasIndex(x => new { x.TenantId, x.LotId });
        b.HasIndex(x => new { x.TenantId, x.SourceDocumentType, x.SourceDocumentId });
        b.ToTable(t => t.HasCheckConstraint("ck_stock_movements_direction", "from_location_id IS NOT NULL OR to_location_id IS NOT NULL"));
        b.ToTable(t => t.HasCheckConstraint("ck_stock_movements_quantity", "quantity > 0"));
    }
}

internal sealed class StockLevelConfiguration : IEntityTypeConfiguration<StockLevel>
{
    public void Configure(EntityTypeBuilder<StockLevel> b)
    {
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.VariantId);
        b.HasOne<Location>().WithMany().HasForeignKey(x => x.LocationId);
        b.HasOne<Lot>().WithMany().HasForeignKey(x => x.LotId);
        // One row per (variant, location, lot); NULL lot counts as a value (NULLS NOT DISTINCT, PG 15+).
        b.HasIndex(x => new { x.TenantId, x.VariantId, x.LocationId, x.LotId }).IsUnique().AreNullsDistinct(false);
        b.Ignore(x => x.Available);
        b.ToTable(t => t.HasCheckConstraint("ck_stock_levels_non_negative", "on_hand >= 0 AND reserved >= 0 AND reserved <= on_hand"));
    }
}

internal sealed class StockReservationConfiguration : IEntityTypeConfiguration<StockReservation>
{
    public void Configure(EntityTypeBuilder<StockReservation> b)
    {
        b.HasOne<StockLevel>().WithMany().HasForeignKey(x => x.StockLevelId);
        b.HasIndex(x => new { x.TenantId, x.SalesOrderLineId });
        b.HasIndex(x => new { x.TenantId, x.VariantId, x.Status });
    }
}

internal sealed class StockAdjustmentConfiguration : IEntityTypeConfiguration<StockAdjustment>
{
    public void Configure(EntityTypeBuilder<StockAdjustment> b)
    {
        b.Property(x => x.Number).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        b.Property(x => x.Version).IsRowVersion();
        b.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.AdjustmentId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class StockAdjustmentLineConfiguration : IEntityTypeConfiguration<StockAdjustmentLine>
{
    public void Configure(EntityTypeBuilder<StockAdjustmentLine> b)
    {
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.VariantId);
        b.HasOne<Location>().WithMany().HasForeignKey(x => x.LocationId);
    }
}

internal sealed class StockTransferConfiguration : IEntityTypeConfiguration<StockTransfer>
{
    public void Configure(EntityTypeBuilder<StockTransfer> b)
    {
        b.Property(x => x.Number).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        b.Property(x => x.Version).IsRowVersion();
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.FromWarehouseId);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.ToWarehouseId);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.TransferId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class StockTransferLineConfiguration : IEntityTypeConfiguration<StockTransferLine>
{
    public void Configure(EntityTypeBuilder<StockTransferLine> b)
    {
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.VariantId);
        b.HasOne<Location>().WithMany().HasForeignKey(x => x.FromLocationId);
        b.HasOne<Location>().WithMany().HasForeignKey(x => x.ToLocationId);
        b.HasOne<Lot>().WithMany().HasForeignKey(x => x.LotId);
    }
}

internal sealed class InventoryCountConfiguration : IEntityTypeConfiguration<InventoryCount>
{
    public void Configure(EntityTypeBuilder<InventoryCount> b)
    {
        b.Property(x => x.Number).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        b.Property(x => x.Version).IsRowVersion();
        b.HasOne(x => x.Warehouse).WithMany().HasForeignKey(x => x.WarehouseId);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.CountId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class InventoryCountLineConfiguration : IEntityTypeConfiguration<InventoryCountLine>
{
    public void Configure(EntityTypeBuilder<InventoryCountLine> b)
    {
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.VariantId);
        b.HasOne<Location>().WithMany().HasForeignKey(x => x.LocationId);
        b.HasOne<Lot>().WithMany().HasForeignKey(x => x.LotId);
    }
}
