namespace MedicalDentaire.Domain.Payments;

/// <summary>
/// Settling documents with an amount (payment, credit note, refund): a document never receives more than what remains
/// due on it, and an amount never spreads beyond itself.
/// </summary>
public static class Allocation
{
    /// <summary>True when <paramref name="amount"/> is more than what remains due (or available) on the document.</summary>
    public static bool Exceeds(decimal amount, decimal remaining) => amount > remaining;

    /// <summary>
    /// Spreads <paramref name="amount"/> over documents in the given order (oldest due first): each takes at most its
    /// remaining balance, documents with nothing due are skipped, and what is left over stays unallocated.
    /// </summary>
    public static IReadOnlyList<(T Document, decimal Amount)> Distribute<T>(decimal amount, IEnumerable<T> documents, Func<T, decimal> remaining)
    {
        var result = new List<(T, decimal)>();
        var left = amount;
        foreach (var document in documents)
        {
            if (left <= 0) break;
            var take = Math.Min(left, remaining(document));
            if (take <= 0) continue;
            result.Add((document, take));
            left -= take;
        }

        return result;
    }
}
