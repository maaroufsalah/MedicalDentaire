using MedicalDentaire.Domain.Accounting;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MedicalDentaire.Infrastructure.Persistence.Configurations;

internal sealed class AccountingSettingsConfiguration : IEntityTypeConfiguration<AccountingSettings>
{
    public void Configure(EntityTypeBuilder<AccountingSettings> b)
    {
        b.HasIndex(x => x.TenantId).IsUnique();
        b.Property(x => x.Version).IsRowVersion();
        b.Property(x => x.StampDutyRate).HasPrecision(9, 4);
        b.Property(x => x.LateFineFirstMonthRate).HasPrecision(9, 4);
        b.Property(x => x.LateFineNextMonthRate).HasPrecision(9, 4);
    }
}

internal sealed class AccountMappingConfiguration : IEntityTypeConfiguration<AccountMapping>
{
    public void Configure(EntityTypeBuilder<AccountMapping> b)
    {
        b.Property(x => x.Key).HasMaxLength(60);
        b.Property(x => x.Account).HasMaxLength(20);
        b.HasIndex(x => new { x.TenantId, x.Key }).IsUnique();
    }
}

internal sealed class PeriodClosureConfiguration : IEntityTypeConfiguration<PeriodClosure>
{
    public void Configure(EntityTypeBuilder<PeriodClosure> b)
    {
        b.Property(x => x.Reason).HasMaxLength(500);
        b.HasIndex(x => new { x.TenantId, x.At });
    }
}
