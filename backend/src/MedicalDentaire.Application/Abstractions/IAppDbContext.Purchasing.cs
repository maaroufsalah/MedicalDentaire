using MedicalDentaire.Domain.Purchasing;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Abstractions;

public partial interface IAppDbContext
{
    DbSet<PurchaseOrder> PurchaseOrders { get; }
    DbSet<PurchaseOrderLine> PurchaseOrderLines { get; }
    DbSet<GoodsReceipt> GoodsReceipts { get; }
    DbSet<GoodsReceiptLine> GoodsReceiptLines { get; }
    DbSet<GoodsReceiptLineSerial> GoodsReceiptLineSerials { get; }
    DbSet<SupplierInvoice> SupplierInvoices { get; }
    DbSet<SupplierReturn> SupplierReturns { get; }
    DbSet<SupplierCreditNote> SupplierCreditNotes { get; }
    DbSet<SupplierCreditAllocation> SupplierCreditAllocations { get; }
    DbSet<PurchasePriceVariance> PurchasePriceVariances { get; }
}
