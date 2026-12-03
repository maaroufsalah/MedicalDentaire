using MedicalDentaire.Domain.Sales;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Infrastructure.Persistence;

public sealed partial class AppDbContext
{
    public DbSet<Quote> Quotes => Set<Quote>();
    public DbSet<SalesOrder> SalesOrders => Set<SalesOrder>();
    public DbSet<SalesOrderLine> SalesOrderLines => Set<SalesOrderLine>();
    public DbSet<DeliveryNote> DeliveryNotes => Set<DeliveryNote>();
    public DbSet<DeliveryNoteLine> DeliveryNoteLines => Set<DeliveryNoteLine>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLine> InvoiceLines => Set<InvoiceLine>();
    public DbSet<CreditNote> CreditNotes => Set<CreditNote>();
    public DbSet<CreditNoteAllocation> CreditNoteAllocations => Set<CreditNoteAllocation>();
}
