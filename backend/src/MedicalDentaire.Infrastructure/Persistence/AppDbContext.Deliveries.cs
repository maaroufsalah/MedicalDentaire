using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Deliveries;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Persistence;

public sealed partial class AppDbContext
{
    public DbSet<Carrier> Carriers => Set<Carrier>();
    public DbSet<DeliverySettings> DeliverySettings => Set<DeliverySettings>();
    public DbSet<Shipment> Shipments => Set<Shipment>();
    public DbSet<ShipmentDeliveryNote> ShipmentDeliveryNotes => Set<ShipmentDeliveryNote>();
    public DbSet<ShipmentEvent> ShipmentEvents => Set<ShipmentEvent>();
    public DbSet<CodRemittance> CodRemittances => Set<CodRemittance>();
    public DbSet<CodRemittanceLine> CodRemittanceLines => Set<CodRemittanceLine>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
}
