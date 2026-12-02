using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Search;

internal sealed partial class GlobalSearchHandler
{
    private async partial Task AddDocumentHitsAsync(List<SearchHit> hits, string term, string like, CancellationToken ct)
    {
        if (term.Length < 3) return;
        if (user.Can(Security.Permissions.Sales.View))
        {
            hits.AddRange(await db.Invoices.AsNoTracking().Where(x => EF.Functions.ILike(x.Number, like)).OrderByDescending(x => x.Number).Take(3)
                .Select(x => new SearchHit("document", x.Id, x.Number, x.Customer!.Name, "/sales/invoices/" + x.Id)).ToListAsync(ct));
            hits.AddRange(await db.SalesOrders.AsNoTracking().Where(x => EF.Functions.ILike(x.Number, like)).OrderByDescending(x => x.Number).Take(3)
                .Select(x => new SearchHit("document", x.Id, x.Number, x.Customer!.Name, "/sales/orders/" + x.Id)).ToListAsync(ct));
            hits.AddRange(await db.DeliveryNotes.AsNoTracking().Where(x => EF.Functions.ILike(x.Number, like)).OrderByDescending(x => x.Number).Take(3)
                .Select(x => new SearchHit("document", x.Id, x.Number, null, "/sales/deliveries/" + x.Id)).ToListAsync(ct));
            hits.AddRange(await db.Quotes.AsNoTracking().Where(x => EF.Functions.ILike(x.Number, like)).OrderByDescending(x => x.Number).Take(3)
                .Select(x => new SearchHit("document", x.Id, x.Number, x.Customer!.Name, "/sales/quotes/" + x.Id)).ToListAsync(ct));
        }

        if (user.Can(Security.Permissions.Purchasing.View))
        {
            hits.AddRange(await db.PurchaseOrders.AsNoTracking().Where(x => EF.Functions.ILike(x.Number, like)).OrderByDescending(x => x.Number).Take(3)
                .Select(x => new SearchHit("document", x.Id, x.Number, x.Supplier!.Name, "/purchasing/orders/" + x.Id)).ToListAsync(ct));
            hits.AddRange(await db.GoodsReceipts.AsNoTracking().Where(x => EF.Functions.ILike(x.Number, like) || (x.SupplierDeliveryRef != null && EF.Functions.ILike(x.SupplierDeliveryRef, like)))
                .OrderByDescending(x => x.Number).Take(3).Select(x => new SearchHit("document", x.Id, x.Number, x.Supplier!.Name, "/purchasing/receipts/" + x.Id)).ToListAsync(ct));
        }
    }
}
