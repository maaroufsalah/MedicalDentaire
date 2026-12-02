using MedicalDentaire.Domain.Partners;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MedicalDentaire.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> b)
    {
        b.Property(x => x.Code).HasMaxLength(30);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Ice).HasMaxLength(15);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Name });
        b.HasIndex(x => new { x.TenantId, x.Email });
        b.HasIndex(x => new { x.TenantId, x.Phone });
        b.HasOne(x => x.PriceList).WithMany().HasForeignKey(x => x.PriceListId);
        b.HasOne(x => x.PaymentTerm).WithMany().HasForeignKey(x => x.PaymentTermId);
        b.HasMany(x => x.Contacts).WithOne().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.ClientCascade);
        b.HasMany(x => x.Addresses).WithOne().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class SupplierConfiguration : IEntityTypeConfiguration<Supplier>
{
    public void Configure(EntityTypeBuilder<Supplier> b)
    {
        b.Property(x => x.Code).HasMaxLength(30);
        b.Property(x => x.Name).HasMaxLength(200);
        b.Property(x => x.Ice).HasMaxLength(15);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.Name });
        b.HasOne(x => x.PaymentTerm).WithMany().HasForeignKey(x => x.PaymentTermId);
        b.HasMany(x => x.Contacts).WithOne().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.ClientCascade);
        b.HasMany(x => x.Addresses).WithOne().HasForeignKey(x => x.SupplierId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class ContactConfiguration : IEntityTypeConfiguration<Contact>
{
    public void Configure(EntityTypeBuilder<Contact> b) =>
        b.ToTable(t => t.HasCheckConstraint("ck_contacts_one_owner", "(customer_id IS NULL) <> (supplier_id IS NULL)"));
}

internal sealed class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> b)
    {
        b.Property(x => x.Country).HasMaxLength(2);
        b.ToTable(t => t.HasCheckConstraint("ck_addresses_one_owner", "(customer_id IS NULL) <> (supplier_id IS NULL)"));
    }
}

internal sealed class CustomerTypePriceListConfiguration : IEntityTypeConfiguration<CustomerTypePriceList>
{
    public void Configure(EntityTypeBuilder<CustomerTypePriceList> b)
    {
        b.HasIndex(x => new { x.TenantId, x.CustomerType }).IsUnique();
        b.HasOne<Domain.Catalog.PriceList>().WithMany().HasForeignKey(x => x.PriceListId);
    }
}
