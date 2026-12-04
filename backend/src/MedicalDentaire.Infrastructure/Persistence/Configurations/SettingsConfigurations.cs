using MedicalDentaire.Domain.Audit;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Settings;
using MedicalDentaire.Domain.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MedicalDentaire.Infrastructure.Persistence.Configurations;

internal sealed class TenantConfiguration : IEntityTypeConfiguration<Tenant>
{
    public void Configure(EntityTypeBuilder<Tenant> b)
    {
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Slug).HasMaxLength(63);
        b.HasIndex(x => x.Slug).IsUnique();
    }
}

internal sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.Property(x => x.TokenHash).HasMaxLength(64);
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => x.UserId);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
    }
}

internal sealed class CompanyProfileConfiguration : IEntityTypeConfiguration<CompanyProfile>
{
    public void Configure(EntityTypeBuilder<CompanyProfile> b)
    {
        b.HasIndex(x => x.TenantId).IsUnique();
        b.Property(x => x.Currency).HasMaxLength(3);
        b.Property(x => x.InternalBarcodePrefix).HasMaxLength(2);
        b.Property(x => x.ShareCapital).HasPrecision(18, 2);
        b.Property(x => x.Sector).HasMaxLength(40).HasDefaultValue("generic");
        b.Property(x => x.BrandColor).HasMaxLength(7);
        b.Property(x => x.DefaultPalette).HasMaxLength(20);
    }
}

internal sealed class TenantDomainConfiguration : IEntityTypeConfiguration<TenantDomain>
{
    public void Configure(EntityTypeBuilder<TenantDomain> b)
    {
        b.Property(x => x.Host).HasMaxLength(253);
        b.HasIndex(x => x.Host).IsUnique();
        b.HasIndex(x => x.TenantId);
        b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId);
    }
}

internal sealed class ShowcaseSiteConfiguration : IEntityTypeConfiguration<ShowcaseSite>
{
    public void Configure(EntityTypeBuilder<ShowcaseSite> b)
    {
        b.HasIndex(x => x.TenantId).IsUnique();
        b.Property(x => x.Content).HasColumnType("jsonb");
        b.Property(x => x.Version).IsRowVersion();
    }
}

internal sealed class ContactRequestConfiguration : IEntityTypeConfiguration<ContactRequest>
{
    public void Configure(EntityTypeBuilder<ContactRequest> b)
    {
        b.Property(x => x.Name).HasMaxLength(120);
        b.Property(x => x.Organization).HasMaxLength(160);
        b.Property(x => x.Phone).HasMaxLength(30);
        b.Property(x => x.Email).HasMaxLength(200);
        b.Property(x => x.Message).HasMaxLength(4000);
        b.Property(x => x.Locale).HasMaxLength(5);
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => new { x.TenantId, x.Status, x.CreatedAt });
    }
}

internal sealed class TaxRateConfiguration : IEntityTypeConfiguration<TaxRate>
{
    public void Configure(EntityTypeBuilder<TaxRate> b)
    {
        b.Property(x => x.Code).HasMaxLength(20);
        b.Property(x => x.Rate).HasPrecision(5, 2);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("is_deleted = false");
    }
}

internal sealed class DocumentSequenceConfiguration : IEntityTypeConfiguration<DocumentSequence>
{
    public void Configure(EntityTypeBuilder<DocumentSequence> b)
    {
        b.Property(x => x.Prefix).HasMaxLength(10);
        b.HasIndex(x => new { x.TenantId, x.DocumentType, x.Year }).IsUnique();
    }
}

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.Property(x => x.Changes).HasColumnType("jsonb");
        b.Property(x => x.EntityId).HasMaxLength(64);
        b.Property(x => x.ParentId).HasMaxLength(64);
        b.Property(x => x.ParentType).HasMaxLength(100);
        b.Property(x => x.Kind).HasMaxLength(20);
        b.Property(x => x.Module).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.At });
        b.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId });
        b.HasIndex(x => new { x.TenantId, x.ParentType, x.ParentId });
        b.HasIndex(x => new { x.TenantId, x.UserId, x.At });
    }
}

internal sealed class FileObjectConfiguration : IEntityTypeConfiguration<FileObject>
{
    public void Configure(EntityTypeBuilder<FileObject> b)
    {
        b.ToTable("file_objects");
        b.Property(x => x.Category).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.EntityType).HasMaxLength(60);
        b.Property(x => x.Variant).HasMaxLength(30);
        b.Property(x => x.StorageKey).HasMaxLength(400);
        b.Property(x => x.OriginalName).HasMaxLength(200);
        b.Property(x => x.ContentType).HasMaxLength(100);
        b.Property(x => x.Sha256).HasMaxLength(64);
        b.HasIndex(x => x.StorageKey).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Category, x.EntityType, x.EntityId });

        // One archived copy per document and language: a second concurrent archive fails here and serves the first.
        b.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId, x.Variant }).IsUnique()
            .HasFilter("category = 'Document' AND is_deleted = false").HasDatabaseName("ux_file_objects_document_archive");
    }
}

internal sealed class ShowcaseServiceConfiguration : IEntityTypeConfiguration<ShowcaseService>
{
    public void Configure(EntityTypeBuilder<ShowcaseService> b)
    {
        b.Property(x => x.Title).HasMaxLength(160);
        b.Property(x => x.TitleAr).HasMaxLength(160);
        b.Property(x => x.Description).HasMaxLength(1200);
        b.Property(x => x.DescriptionAr).HasMaxLength(1200);
        b.Property(x => x.Icon).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.SortOrder });
    }
}
