using MedicalDentaire.Domain.Accounting;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Abstractions;

public partial interface IAppDbContext
{
    DbSet<AccountingSettings> AccountingSettings { get; }
    DbSet<AccountMapping> AccountMappings { get; }
    DbSet<PeriodClosure> PeriodClosures { get; }
}
