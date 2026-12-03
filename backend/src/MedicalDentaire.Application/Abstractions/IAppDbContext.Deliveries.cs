using MedicalDentaire.Domain.Common;
using MedicalDentaire.Domain.Deliveries;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Abstractions;

public partial interface IAppDbContext
{
    DbSet<Carrier> Carriers { get; }
    DbSet<DeliverySettings> DeliverySettings { get; }
    DbSet<Shipment> Shipments { get; }
    DbSet<ShipmentDeliveryNote> ShipmentDeliveryNotes { get; }
    DbSet<ShipmentEvent> ShipmentEvents { get; }
    DbSet<CodRemittance> CodRemittances { get; }
    DbSet<CodRemittanceLine> CodRemittanceLines { get; }
    DbSet<OutboxMessage> OutboxMessages { get; }
}
