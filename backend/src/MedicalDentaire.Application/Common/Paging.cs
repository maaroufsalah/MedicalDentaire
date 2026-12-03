using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;

namespace MedicalDentaire.Application.Common;

/// <summary>Query-string paging contract shared by every list: ?page=1&amp;pageSize=20&amp;sortBy=name&amp;sortDir=asc&amp;q=...</summary>
public record PageRequest(int Page = 1, int PageSize = 20, string? SortBy = null, string? SortDir = null, string? Q = null)
{
    public const int MaxPageSize = 200;

    public int SafePage => Math.Max(1, Page);
    public int SafePageSize => Math.Clamp(PageSize, 1, MaxPageSize);
    public bool Descending => string.Equals(SortDir, "desc", StringComparison.OrdinalIgnoreCase);

    /// <summary>ILIKE pattern for the free-text search, with wildcards escaped.</summary>
    public string? Like => string.IsNullOrWhiteSpace(Q)
        ? null
        : "%" + Q.Trim().Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}

public static class Paging
{
    /// <summary>Sorts by a whitelisted key (unknown keys fall back to the default, never to raw input).</summary>
    public static IQueryable<T> SortBy<T>(this IQueryable<T> query, PageRequest request,
        IReadOnlyDictionary<string, Expression<Func<T, object?>>> sortable, string defaultKey, bool defaultDescending = false)
    {
        var key = request.SortBy is not null && sortable.ContainsKey(request.SortBy) ? request.SortBy : defaultKey;
        var descending = request.SortBy is null ? defaultDescending : request.Descending;
        var selector = sortable[key];
        return descending ? query.OrderByDescending(selector) : query.OrderBy(selector);
    }

    public static async Task<PagedResult<T>> ToPageAsync<T>(this IQueryable<T> query, PageRequest request, CancellationToken cancellationToken)
    {
        var total = await query.CountAsync(cancellationToken);
        var items = await query.Skip((request.SafePage - 1) * request.SafePageSize).Take(request.SafePageSize).ToListAsync(cancellationToken);
        return new PagedResult<T>(items, total, request.SafePage, request.SafePageSize);
    }
}

public sealed record Option(Guid Id, string Label, string? Code = null);

/// <summary>Names of the global query filters (same values as the DbContext), to lift one explicitly.</summary>
public static class QueryFilters
{
    public const string Tenant = "Tenant";
    public const string SoftDelete = "SoftDelete";
}
