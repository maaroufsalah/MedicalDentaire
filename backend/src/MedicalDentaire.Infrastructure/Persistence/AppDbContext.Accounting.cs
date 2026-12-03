using MedicalDentaire.Domain.Accounting;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Persistence;

public sealed partial class AppDbContext
{
    public DbSet<AccountingSettings> AccountingSettings => Set<AccountingSettings>();
    public DbSet<AccountMapping> AccountMappings => Set<AccountMapping>();
    public DbSet<PeriodClosure> PeriodClosures => Set<PeriodClosure>();
}
