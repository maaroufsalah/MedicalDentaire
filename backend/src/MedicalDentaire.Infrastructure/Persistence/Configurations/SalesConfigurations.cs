using MedicalDentaire.Domain.Catalog;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MedicalDentaire.Infrastructure.Persistence.Configurations;

internal sealed class QuoteConfiguration : IEntityTypeConfiguration<Quote>
{
    public void Configure(EntityTypeBuilder<Quote> b)
    {
        DocumentMapping.Header(b);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.QuoteId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class QuoteLineConfiguration : IEntityTypeConfiguration<QuoteLine>
{
    public void Configure(EntityTypeBuilder<QuoteLine> b) => DocumentMapping.Line(b);
}

internal sealed class SalesOrderConfiguration : IEntityTypeConfiguration<SalesOrder>
{
    public void Configure(EntityTypeBuilder<SalesOrder> b)
    {
        DocumentMapping.Header(b);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
        b.HasOne<Quote>().WithMany().HasForeignKey(x => x.QuoteId);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId);
        b.HasOne<PriceList>().WithMany().HasForeignKey(x => x.PriceListId);
        b.Property(x => x.ExternalReference).HasMaxLength(64);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.SalesOrderId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class SalesOrderLineConfiguration : IEntityTypeConfiguration<SalesOrderLine>
{
    public void Configure(EntityTypeBuilder<SalesOrderLine> b)
    {
        DocumentMapping.Line(b);
        b.HasOne<QuoteLine>().WithMany().HasForeignKey(x => x.QuoteLineId);
    }
}

internal sealed class DeliveryNoteConfiguration : IEntityTypeConfiguration<DeliveryNote>
{
    public void Configure(EntityTypeBuilder<DeliveryNote> b)
    {
        b.Property(x => x.Number).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        b.Property(x => x.Version).IsRowVersion();
        b.HasOne(x => x.SalesOrder).WithMany().HasForeignKey(x => x.SalesOrderId);
        b.HasOne<Domain.Partners.Customer>().WithMany().HasForeignKey(x => x.CustomerId);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.DeliveryNoteId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class DeliveryNoteLineConfiguration : IEntityTypeConfiguration<DeliveryNoteLine>
{
    public void Configure(EntityTypeBuilder<DeliveryNoteLine> b)
    {
        b.HasOne<SalesOrderLine>().WithMany().HasForeignKey(x => x.SalesOrderLineId);
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.VariantId);
        b.HasOne<Location>().WithMany().HasForeignKey(x => x.LocationId);
        b.HasOne<Lot>().WithMany().HasForeignKey(x => x.LotId);
    }
}

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> b)
    {
        DocumentMapping.Header(b);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
        b.HasOne<SalesOrder>().WithMany().HasForeignKey(x => x.SalesOrderId);
        b.HasIndex(x => new { x.TenantId, x.Uuid }).IsUnique();
        b.Property(x => x.DgiStatus).HasMaxLength(30);
        b.Property(x => x.DgiReference).HasMaxLength(100);
        b.Property(x => x.TicketNumber).HasMaxLength(40);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.InvoiceId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> b)
    {
        DocumentMapping.Line(b);
        b.HasOne<DeliveryNoteLine>().WithMany().HasForeignKey(x => x.DeliveryNoteLineId);
        b.HasOne<SalesOrderLine>().WithMany().HasForeignKey(x => x.SalesOrderLineId);
        b.HasOne<Domain.Deliveries.Shipment>().WithMany().HasForeignKey(x => x.ShipmentId);
    }
}

internal sealed class CreditNoteConfiguration : IEntityTypeConfiguration<CreditNote>
{
    public void Configure(EntityTypeBuilder<CreditNote> b)
    {
        DocumentMapping.Header(b);
        b.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId);
        b.HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceId);
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.CreditNoteId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class CreditNoteLineConfiguration : IEntityTypeConfiguration<CreditNoteLine>
{
    public void Configure(EntityTypeBuilder<CreditNoteLine> b)
    {
        DocumentMapping.Line(b);
        b.HasOne<InvoiceLine>().WithMany().HasForeignKey(x => x.InvoiceLineId);
        b.HasOne<Lot>().WithMany().HasForeignKey(x => x.LotId);
    }
}

internal sealed class CreditNoteAllocationConfiguration : IEntityTypeConfiguration<CreditNoteAllocation>
{
    public void Configure(EntityTypeBuilder<CreditNoteAllocation> b)
    {
        b.HasOne<CreditNote>().WithMany().HasForeignKey(x => x.CreditNoteId);
        b.HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceId);
        b.ToTable(t => t.HasCheckConstraint("ck_credit_note_allocations_amount", "amount > 0"));
    }
}
