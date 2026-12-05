using MedicalDentaire.Domain.Catalog;
using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Deliveries;
using MedicalDentaire.Domain.Identity;
using MedicalDentaire.Domain.Partners;
using MedicalDentaire.Domain.Payments;
using MedicalDentaire.Domain.Sales;
using MedicalDentaire.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MedicalDentaire.Infrastructure.Persistence.Configurations;

internal sealed class CarrierConfiguration : IEntityTypeConfiguration<Carrier>
{
    public void Configure(EntityTypeBuilder<Carrier> b)
    {
        b.Property(x => x.Name).HasMaxLength(120);
        b.Property(x => x.Phone).HasMaxLength(40);
        b.Property(x => x.TrackingUrlTemplate).HasMaxLength(300);
        b.Property(x => x.AdapterKey).HasMaxLength(40);
        b.Property(x => x.CodCommissionPercent).HasPrecision(5, 2);
        b.HasIndex(x => new { x.TenantId, x.Name }).IsUnique().HasFilter("is_deleted = false");
    }
}

internal sealed class DeliverySettingsConfiguration : IEntityTypeConfiguration<DeliverySettings>
{
    public void Configure(EntityTypeBuilder<DeliverySettings> b)
    {
        b.HasIndex(x => x.TenantId).IsUnique();
        b.HasOne<ProductVariant>().WithMany().HasForeignKey(x => x.FeeVariantId);
    }
}

internal sealed class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> b)
    {
        b.Ignore(x => x.DomainEvents);
        b.Property(x => x.Number).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        b.HasIndex(x => new { x.TenantId, x.ScheduledDate, x.Status });
        b.HasIndex(x => new { x.TenantId, x.DriverId, x.ScheduledDate });
        b.Property(x => x.Version).IsRowVersion();
        b.Property(x => x.TrackingNumber).HasMaxLength(80);
        b.Property(x => x.AddressLine1).HasMaxLength(200);
        b.Property(x => x.AddressLine2).HasMaxLength(200);
        b.Property(x => x.City).HasMaxLength(100);
        b.Property(x => x.PostalCode).HasMaxLength(20);
        b.Property(x => x.ContactName).HasMaxLength(120);
        b.Property(x => x.ContactPhone).HasMaxLength(40);
        b.Property(x => x.WeightKg).HasPrecision(10, 3);
        b.Property(x => x.CollectedReference).HasMaxLength(100);
        b.Property(x => x.ReceiverName).HasMaxLength(120);
        b.Property(x => x.FailureReason).HasMaxLength(300);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasOne<Customer>().WithMany().HasForeignKey(x => x.CustomerId);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.DriverId);
        b.HasOne<Carrier>().WithMany().HasForeignKey(x => x.CarrierId);
        b.HasOne<FileObject>().WithMany().HasForeignKey(x => x.SignatureFileId);
        b.HasOne<FileObject>().WithMany().HasForeignKey(x => x.PhotoFileId);
        b.HasOne<CodRemittance>().WithMany().HasForeignKey(x => x.CodRemittanceId);
        b.HasMany(x => x.DeliveryNotes).WithOne().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.ClientCascade);
        b.HasMany(x => x.History).WithOne().HasForeignKey(x => x.ShipmentId).OnDelete(DeleteBehavior.ClientCascade);
        b.ToTable(t => t.HasCheckConstraint("ck_shipments_amounts", "cod_amount >= 0 AND delivery_fee >= 0 AND parcels >= 0"));
    }
}

internal sealed class ShipmentDeliveryNoteConfiguration : IEntityTypeConfiguration<ShipmentDeliveryNote>
{
    public void Configure(EntityTypeBuilder<ShipmentDeliveryNote> b)
    {
        b.HasOne<DeliveryNote>().WithMany().HasForeignKey(x => x.DeliveryNoteId);
        b.HasIndex(x => new { x.TenantId, x.ShipmentId, x.DeliveryNoteId }).IsUnique();
        b.HasIndex(x => x.DeliveryNoteId);
    }
}

internal sealed class ShipmentEventConfiguration : IEntityTypeConfiguration<ShipmentEvent>
{
    public void Configure(EntityTypeBuilder<ShipmentEvent> b)
    {
        b.Property(x => x.Note).HasMaxLength(300);
        b.HasIndex(x => new { x.ShipmentId, x.At });
    }
}

internal sealed class CodRemittanceConfiguration : IEntityTypeConfiguration<CodRemittance>
{
    public void Configure(EntityTypeBuilder<CodRemittance> b)
    {
        b.Ignore(x => x.DomainEvents);
        b.Property(x => x.Number).HasMaxLength(40);
        b.HasIndex(x => new { x.TenantId, x.Number }).IsUnique();
        b.Property(x => x.Version).IsRowVersion();
        b.Property(x => x.Reference).HasMaxLength(100);
        b.Property(x => x.Notes).HasMaxLength(1000);
        b.HasOne<User>().WithMany().HasForeignKey(x => x.DriverId);
        b.HasOne<Carrier>().WithMany().HasForeignKey(x => x.CarrierId);
        b.HasOne<CashSession>().WithMany().HasForeignKey(x => x.CashSessionId);
        b.HasMany(x => x.Lines).WithOne().HasForeignKey(x => x.CodRemittanceId).OnDelete(DeleteBehavior.ClientCascade);
    }
}

internal sealed class CodRemittanceLineConfiguration : IEntityTypeConfiguration<CodRemittanceLine>
{
    public void Configure(EntityTypeBuilder<CodRemittanceLine> b)
    {
        b.Property(x => x.DifferenceReason).HasMaxLength(300);
        b.HasOne<Shipment>().WithMany().HasForeignKey(x => x.ShipmentId);
        b.HasOne<Payment>().WithMany().HasForeignKey(x => x.PaymentId);
        b.ToTable(t => t.HasCheckConstraint("ck_cod_remittance_lines_amounts", "expected >= 0 AND remitted >= 0 AND carrier_fee >= 0"));
    }
}

internal sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> b)
    {
        b.Property(x => x.Type).HasMaxLength(120);
        b.Property(x => x.Payload).HasColumnType("jsonb");
        b.Property(x => x.Error).HasMaxLength(2000);

        // The publisher reads the unprocessed messages in order.
        b.HasIndex(x => new { x.ProcessedAt, x.OccurredAt });
    }
}
