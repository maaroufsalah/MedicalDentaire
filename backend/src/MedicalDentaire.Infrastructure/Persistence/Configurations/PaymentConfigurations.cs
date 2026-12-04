using MedicalDentaire.Domain.Partners;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Purchasing;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Stock;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MedicalDentaire.Infrastructure.Persistence.Configurations;

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.Property(x => x.Number).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.PaymentDate });
        b.Property(x => x.Version).IsRowVersion();
        b.Property(x => x.Reference).HasMaxLength(100);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId);
        b.HasOne<Supplier>().WithMany().HasForeignKey(x => x.SupplierId);
        b.HasOne<CashSession>().WithMany().HasForeignKey(x => x.CashSessionId);
        b.HasMany(x => x.Allocations).WithOne().HasForeignKey(x => x.PaymentId).OnDelete(DeleteBehavior.ClientCascade);
        b.ToTable(t => t.HasCheckConstraint("ck_payments_partner", "(customer_id IS NULL) <> (supplier_id IS NULL)"));
        b.ToTable(t => t.HasCheckConstraint("ck_payments_amount", "amount > 0"));
    }
}

internal sealed class PaymentAllocationConfiguration : IEntityTypeConfiguration<PaymentAllocation>
{
    public void Configure(EntityTypeBuilder<PaymentAllocation> b)
    {
        b.HasOne<Invoice>().WithMany().HasForeignKey(x => x.InvoiceId);
        b.HasOne<SupplierInvoice>().WithMany().HasForeignKey(x => x.SupplierInvoiceId);
        b.HasOne<CreditNote>().WithMany().HasForeignKey(x => x.CreditNoteId);
        b.ToTable(t => t.HasCheckConstraint("ck_payment_allocations_target", "num_nonnulls(invoice_id, supplier_invoice_id, credit_note_id) = 1"));
    }
}

internal sealed class CashRegisterConfiguration : IEntityTypeConfiguration<CashRegister>
{
    public void Configure(EntityTypeBuilder<CashRegister> b)
    {
        b.Property(x => x.Code).HasMaxLength(20);
        b.HasIndex(x => new { x.TenantId, x.Code }).IsUnique().HasFilter("is_deleted = false");
        b.HasOne<Warehouse>().WithMany().HasForeignKey(x => x.WarehouseId);
    }
}

internal sealed class PosSettingsConfiguration : IEntityTypeConfiguration<PosSettings>
{
    public void Configure(EntityTypeBuilder<PosSettings> b)
    {
        b.HasIndex(x => x.TenantId).IsUnique();
        b.Property(x => x.Version).IsRowVersion();
        b.Property(x => x.TicketFooter).HasMaxLength(300);
    }
}

internal sealed class CashSessionConfiguration : IEntityTypeConfiguration<CashSession>
{
    public void Configure(EntityTypeBuilder<CashSession> b)
    {
        b.Property(x => x.Number).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        b.Property(x => x.Version).IsRowVersion();
        b.HasOne(x => x.CashRegister).WithMany().HasForeignKey(x => x.CashRegisterId);
        // At most one open session per register.
        b.HasIndex(x => new { x.TenantId, x.CashRegisterId }).IsUnique().HasFilter("status = 'Open'");
        b.HasMany(x => x.Movements).WithOne().HasForeignKey(x => x.CashSessionId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class CashMovementConfiguration : IEntityTypeConfiguration<CashMovement>
{
    public void Configure(EntityTypeBuilder<CashMovement> b) => b.HasOne<Payment>().WithMany().HasForeignKey(x => x.PaymentId);
}
