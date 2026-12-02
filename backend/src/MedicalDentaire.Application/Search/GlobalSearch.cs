using MedicalDentaire.Application.Abstractions;
using MedicalDentaire.Application.Messaging;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Search;

public sealed record SearchHit(string Kind, Guid Id, string Label, string? Sub, string Href);

/// <summary>
/// Topbar search: an exact barcode or SKU wins, then names. Each provider returns a few hits and only
/// what the caller may see (permissions are checked per kind).
/// </summary>
public sealed record GlobalSearch(string Q) : IQuery<IReadOnlyList<SearchHit>>;

internal sealed partial class GlobalSearchHandler(IAppDbContext db, ICurrentUser user) : IQueryHandler<GlobalSearch, IReadOnlyList<SearchHit>>
{
    private const int PerKind = 6;

    public async Task<IReadOnlyList<SearchHit>> Handle(GlobalSearch q, CancellationToken ct)
    {
        var term = q.Q?.Trim() ?? "";
        if (term.Length < 2) return [];
        var like = "%" + term.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        var hits = new List<SearchHit>();

        if (user.Can(Security.Permissions.Catalog.View))
        {
            var upper = term.ToUpperInvariant();
            hits.AddRange(await db.Variants.AsNoTracking()
                .Where(v => v.Barcodes.Any(b => b.Code == term) || v.Sku == upper || EF.Functions.ILike(v.Sku, like) || EF.Functions.ILike(v.Product!.Name, like))
                .OrderByDescending(v => v.Barcodes.Any(b => b.Code == term) || v.Sku == upper).ThenBy(v => v.Product!.Name)
                .Take(PerKind)
                .Select(v => new SearchHit("product", v.ProductId, v.Name == null ? v.Product!.Name : v.Product!.Name + " — " + v.Name, v.Sku, "/catalog/products/" + v.ProductId))
                .ToListAsync(ct));
        }

        await AddModuleHitsAsync(hits, term, like, ct);
        return hits;
    }

    /// <summary>Partners and documents are added by their modules.</summary>
    private partial Task AddModuleHitsAsync(List<SearchHit> hits, string term, string like, CancellationToken ct);
}
