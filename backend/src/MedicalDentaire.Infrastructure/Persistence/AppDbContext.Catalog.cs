using MedicalDentaire.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Persistence;

public sealed partial class AppDbContext
{
    public DbSet<UnitOfMeasure> Units => Set<UnitOfMeasure>();
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Category> Categories => Set<Category>();
}
