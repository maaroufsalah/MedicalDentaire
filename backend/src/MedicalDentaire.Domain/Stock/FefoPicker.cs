namespace MedicalDentaire.Domain.Stock;

/// <summary>
/// FEFO (first expired, first out) then FIFO picking over sources the caller has already sorted (the database query
/// orders by expiry, lots without expiry after dated ones, untracked stock last, then the oldest lot first, and leaves
/// out expired or blocked lots).
/// </summary>
public static class FefoPicker
{
    /// <summary>
    /// Takes up to <paramref name="quantity"/> from sources in picking order, each giving at most its
    /// <paramref name="available"/> quantity; sources with nothing free are skipped. The sum taken never exceeds the
    /// quantity asked nor what is available; a shortage is simply what is left untaken.
    /// </summary>
    public static IReadOnlyList<(T Source, decimal Quantity)> Pick<T>(IEnumerable<T> sources, decimal quantity, Func<T, decimal> available)
    {
        var picked = new List<(T, decimal)>();
        var remaining = quantity;
        foreach (var source in sources)
        {
            if (remaining <= 0) break;
            var take = Math.Min(available(source), remaining);
            if (take <= 0) continue;
            picked.Add((source, take));
            remaining -= take;
        }

        return picked;
    }
}
