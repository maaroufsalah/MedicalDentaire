using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Search;

internal sealed partial class GlobalSearchHandler
{
    private async partial Task AddModuleHitsAsync(List<SearchHit> hits, string term, string like, CancellationToken ct)
    {
        if (user.Can(Security.Permissions.Partners.View))
        {
            hits.AddRange(await db.Customers.AsNoTracking()
                .Where(c => EF.Functions.ILike(c.Name, like) || EF.Functions.ILike(c.Code, like) || c.Ice == term || c.Phone == term)
                .OrderBy(c => c.Name).Take(PerKind)
                .Select(c => new SearchHit("customer", c.Id, c.Name, c.Code, "/partners/customers/" + c.Id)).ToListAsync(ct));
            hits.AddRange(await db.Suppliers.AsNoTracking()
                .Where(c => EF.Functions.ILike(c.Name, like) || EF.Functions.ILike(c.Code, like) || c.Ice == term)
                .OrderBy(c => c.Name).Take(PerKind)
                .Select(c => new SearchHit("supplier", c.Id, c.Name, c.Code, "/partners/suppliers/" + c.Id)).ToListAsync(ct));
        }

        await AddDocumentHitsAsync(hits, term, like, ct);
    }

    /// <summary>Documents by number, added by the purchasing and sales modules.</summary>
    private partial Task AddDocumentHitsAsync(List<SearchHit> hits, string term, string like, CancellationToken ct);
}
