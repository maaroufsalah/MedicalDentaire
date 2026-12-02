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
        b.HasIndex(x => new { x.TenantId, x.At });
        b.HasIndex(x => new { x.TenantId, x.EntityType, x.EntityId });
    }
}
