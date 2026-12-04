using MedicalDentaire.Domain.Catalog;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MedicalDentaire.Infrastructure.Persistence.Configurations;

internal sealed class UnitConfiguration : IEntityTypeConfiguration<UnitOfMeasure>
{
    public void Configure(EntityTypeBuilder<UnitOfMeasure> b)
    {
        b.Property(x => x.Code).HasMaxLength(20);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("is_deleted = false");
    }
}

internal sealed class BrandConfiguration : IEntityTypeConfiguration<Brand>
{
    public void Configure(EntityTypeBuilder<Brand> b) =>
        b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique().HasFilter("is_deleted = false");
}

internal sealed class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.HasOne(x => x.Parent).WithMany().HasForeignKey(x => x.ParentId);
        b.HasIndex(x => new { x.TenantId, x.ParentId, x.Name }).IsUnique().HasFilter("is_deleted = false");
        b.Property(x => x.SiteDescription).HasMaxLength(1200);
        b.Property(x => x.SiteDescriptionAr).HasMaxLength(1200);
        b.HasOne<Domain.Settings.FileObject>().WithMany().HasForeignKey(x => x.ImageFileId);
    }
}
