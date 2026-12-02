using MedicalDentaire.Domain.Catalog;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Abstractions;

public partial interface IAppDbContext
{
    DbSet<Product> Products { get; }
    DbSet<ProductVariant> Variants { get; }
    DbSet<Barcode> Barcodes { get; }
    DbSet<PriceList> PriceLists { get; }
    DbSet<PriceListItem> PriceListItems { get; }
}
