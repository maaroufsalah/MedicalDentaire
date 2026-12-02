using MedicalDentaire.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Abstractions;

public partial interface IAppDbContext
{
    DbSet<UnitOfMeasure> Units { get; }
    DbSet<Brand> Brands { get; }
    DbSet<Category> Categories { get; }
}
