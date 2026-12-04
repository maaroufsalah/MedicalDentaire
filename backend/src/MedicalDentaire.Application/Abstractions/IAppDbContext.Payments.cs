using MedicalDentaire.Domain.Payments;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Abstractions;

public partial interface IAppDbContext
{
    DbSet<Payment> Payments { get; }
    DbSet<PaymentAllocation> PaymentAllocations { get; }
    DbSet<CashRegister> CashRegisters { get; }
    DbSet<CashSession> CashSessions { get; }
    DbSet<CashMovement> CashMovements { get; }
    DbSet<PosSettings> PosSettings { get; }
}
