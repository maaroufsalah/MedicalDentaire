using MedicalDentaire.Domain.Partners;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Abstractions;

public partial interface IAppDbContext
{
    DbSet<Customer> Customers { get; }
    DbSet<Supplier> Suppliers { get; }
    DbSet<Contact> Contacts { get; }
    DbSet<Address> Addresses { get; }
    DbSet<CustomerTypePriceList> CustomerTypePriceLists { get; }
}
