using MedicalDentaire.Domain.Catalog;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MedicalDentaire.Infrastructure.Persistence.Configurations;

internal static class DocumentMapping
{
    public static void Header<T>(EntityTypeBuilder<T> b) where T : Domain.Common.PricedDocument
    {
        b.Property(x => x.Number).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.DocumentDate });
        b.Property(x => x.Version).IsRowVersion();
        b.Property(x => x.Notes).HasMaxLength(2000);
    }

    public static void Line<T>(EntityTypeBuilder<T> b) where T : Domain.Common.PricedLine
    {
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.VariantId);
        b.Property(x => x.TaxRate).HasPrecision(5, 2);
        b.Property(x => x.DiscountPercent).HasPrecision(5, 2);
    }
}

internal sealed class PurchaseOrderConfiguration : IEntityTypeConfiguration<PurchaseOrder>
{
    public void Configure(EntityTypeBuilder<PurchaseOrder> b)
    {
        DocumentMapping.Header(b);
        b.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.PurchaseOrderId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class PurchaseOrderLineConfiguration : IEntityTypeConfiguration<PurchaseOrderLine>
{
    public void Configure(EntityTypeBuilder<PurchaseOrderLine> b) => DocumentMapping.Line(b);
}

internal sealed class GoodsReceiptConfiguration : IEntityTypeConfiguration<GoodsReceipt>
{
    public void Configure(EntityTypeBuilder<GoodsReceipt> b)
    {
        b.Property(x => x.Number).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        b.Property(x => x.Version).IsRowVersion();
        b.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId);
        b.HasOne(x => x.PurchaseOrder).WithMany().HasForeignKey(x => x.PurchaseOrderId);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.GoodsReceiptId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class GoodsReceiptLineConfiguration : IEntityTypeConfiguration<GoodsReceiptLine>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptLine> b)
    {
        b.HasOne<PurchaseOrderLine>().WithMany().HasForeignKey(x => x.PurchaseOrderLineId);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.VariantId);
        b.HasOne<Lot>().WithMany().HasForeignKey(x => x.LotId);
        b.HasOne<Location>().WithMany().HasForeignKey(x => x.LocationId);
        b.HasOne<FileObject>().WithMany().HasForeignKey(x => x.PhotoFileId);
        b.Property(x => x.LotNumber).HasMaxLength(64);
    }
}

internal sealed class GoodsReceiptLineSerialConfiguration : IEntityTypeConfiguration<GoodsReceiptLineSerial>
{
    public void Configure(EntityTypeBuilder<GoodsReceiptLineSerial> b)
    {
        b.HasKey(x => new { x.GoodsReceiptLineId, x.SerialNumberId });
        b.HasOne<GoodsReceiptLine>().WithMany().HasForeignKey(x => x.GoodsReceiptLineId);
        b.HasOne<SerialNumber>().WithMany().HasForeignKey(x => x.SerialNumberId);
    }
}

internal sealed class SupplierInvoiceConfiguration : IEntityTypeConfiguration<SupplierInvoice>
{
    public void Configure(EntityTypeBuilder<SupplierInvoice> b)
    {
        DocumentMapping.Header(b);
        b.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.SupplierInvoiceId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class SupplierInvoiceLineConfiguration : IEntityTypeConfiguration<SupplierInvoiceLine>
{
    public void Configure(EntityTypeBuilder<SupplierInvoiceLine> b)
    {
        DocumentMapping.Line(b);
        b.HasOne<GoodsReceiptLine>().WithMany().HasForeignKey(x => x.GoodsReceiptLineId);
    }
}

internal sealed class SupplierReturnConfiguration : IEntityTypeConfiguration<SupplierReturn>
{
    public void Configure(EntityTypeBuilder<SupplierReturn> b)
    {
        b.Property(x => x.Number).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        b.Property(x => x.Version).IsRowVersion();
        b.HasOne<GoodsReceipt>().WithMany().HasForeignKey(x => x.GoodsReceiptId);
        b.HasOne<Domain.Partners.Supplier>().WithMany().HasForeignKey(x => x.SupplierId);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.SupplierReturnId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class SupplierReturnLineConfiguration : IEntityTypeConfiguration<SupplierReturnLine>
{
    public void Configure(EntityTypeBuilder<SupplierReturnLine> b) => b.HasOne<GoodsReceiptLine>().WithMany().HasForeignKey(x => x.GoodsReceiptLineId);
}

internal sealed class SupplierCreditNoteConfiguration : IEntityTypeConfiguration<SupplierCreditNote>
{
    public void Configure(EntityTypeBuilder<SupplierCreditNote> b)
    {
        DocumentMapping.Header(b);
        b.Property(x => x.SupplierReference).HasMaxLength(100);
        b.Property(x => x.Reason).HasMaxLength(300);
        b.HasOne(x => x.Supplier).WithMany().HasForeignKey(x => x.SupplierId);
        b.HasOne<SupplierInvoice>().WithMany().HasForeignKey(x => x.SupplierInvoiceId);
        b.HasOne<SupplierReturn>().WithMany().HasForeignKey(x => x.SupplierReturnId);

        // A supplier return is credited once.
        b.HasIndex(x => new { x.TenantId, x.SupplierReturnId }).IsUnique().HasFilter("supplier_return_id IS NOT NULL AND status <> 'Cancelled'");
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.SupplierCreditNoteId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class SupplierCreditNoteLineConfiguration : IEntityTypeConfiguration<SupplierCreditNoteLine>
{
    public void Configure(EntityTypeBuilder<SupplierCreditNoteLine> b)
    {
        DocumentMapping.Line(b);
        b.HasOne<GoodsReceiptLine>().WithMany().HasForeignKey(x => x.GoodsReceiptLineId);
    }
}

internal sealed class SupplierCreditAllocationConfiguration : IEntityTypeConfiguration<SupplierCreditAllocation>
{
    public void Configure(EntityTypeBuilder<SupplierCreditAllocation> b)
    {
        b.HasOne<SupplierCreditNote>().WithMany().HasForeignKey(x => x.SupplierCreditNoteId);
        b.HasOne<SupplierInvoice>().WithMany().HasForeignKey(x => x.SupplierInvoiceId);
        b.ToTable(t => t.HasCheckConstraint("ck_supplier_credit_allocations_amount", "amount > 0"));
    }
}

internal sealed class PurchasePriceVarianceConfiguration : IEntityTypeConfiguration<PurchasePriceVariance>
{
    public void Configure(EntityTypeBuilder<PurchasePriceVariance> b)
    {
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.VariantId);
        b.HasOne<GoodsReceipt>().WithMany().HasForeignKey(x => x.GoodsReceiptId);
        b.HasOne<GoodsReceiptLine>().WithMany().HasForeignKey(x => x.GoodsReceiptLineId);
        b.HasOne<SupplierInvoice>().WithMany().HasForeignKey(x => x.SupplierInvoiceId);
        b.HasOne<SupplierCreditNote>().WithMany().HasForeignKey(x => x.SupplierCreditNoteId);
        b.HasIndex(x => new { x.TenantId, x.VarianceDate });
    }
}
