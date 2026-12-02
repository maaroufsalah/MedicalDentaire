using MedicalDentaire.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MedicalDentaire.Infrastructure.Persistence.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.Property(x => x.Name).HasMaxLength(250);
        b.Property(x => x.NameAr).HasMaxLength(250);
        b.Property(x => x.Description).HasMaxLength(4000);
        b.HasOne(x => x.Category).WithMany().HasForeignKey(x => x.CategoryId);
        b.HasOne(x => x.Brand).WithMany().HasForeignKey(x => x.BrandId);
        b.HasOne(x => x.Unit).WithMany().HasForeignKey(x => x.UnitId);
        b.HasOne(x => x.TaxRate).WithMany().HasForeignKey(x => x.TaxRateId);
        b.HasMany(x => x.Variants).WithOne(v => v.Product).HasForeignKey(v => v.ProductId);
        b.HasIndex(x => new { x.TenantId, x.Name });
    }
}

internal sealed class VariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> b)
    {
        b.ToTable("product_variants");
        b.Property(x => x.Sku).HasMaxLength(64);
        b.Property(x => x.Attributes).HasColumnType("jsonb");
        // SKU unique per tenant, among live variants (a soft-deleted SKU can be reused).
        b.HasIndex(x => new { x.TenantId, x.Sku }).IsUnique().HasFilter("is_deleted = false");
        b.HasMany(x => x.Barcodes).WithOne().HasForeignKey(x => x.VariantId).OnDelete(DeleteBehavior.ClientCascade);
        b.Ignore(x => x.DisplayName);
    }
}

internal sealed class BarcodeConfiguration : IEntityTypeConfiguration<Barcode>
{
    public void Configure(EntityTypeBuilder<Barcode> b)
    {
        b.Property(x => x.Code).HasMaxLength(64);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
    }
}

internal sealed class PriceListConfiguration : IEntityTypeConfiguration<PriceList>
{
    public void Configure(EntityTypeBuilder<PriceList> b)
    {
        b.Property(x => x.Code).HasMaxLength(30);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("is_deleted = false");
        b.HasMany(x => x.Items).WithOne().HasForeignKey(x => x.PriceListId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class PriceListItemConfiguration : IEntityTypeConfiguration<PriceListItem>
{
    public void Configure(EntityTypeBuilder<PriceListItem> b)
    {
        b.HasOne(x => x.Variant).WithMany().HasForeignKey(x => x.VariantId);
        b.HasIndex(x => new { x.TenantId, x.PriceListId, x.VariantId, x.MinQuantity }).IsUnique();
    }
}
