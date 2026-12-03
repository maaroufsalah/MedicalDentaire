namespace MedicalDentaire.Domain.Common;

/// <summary>Small helper so every document checks its status transitions the same way.</summary>
public static class Transitions
{
    public static void Ensure<TStatus>(TStatus current, TStatus target, IReadOnlyDictionary<TStatus, TStatus[]> allowed)
        where TStatus : struct, Enum
    {
        if (!allowed.TryGetValue(current, out var targets) || !targets.Contains(target))
        {
            throw new DomainException("INVALID_STATUS_TRANSITION", $"Cannot move from {current} to {target}.", new Dictionary<string, object?> { ["from"] = current.ToString(), ["to"] = target.ToString() });
        }
    }

    public static void EnsureIn<TStatus>(TStatus current, params TStatus[] expected)
        where TStatus : struct, Enum
    {
        if (!expected.Contains(current))
        {
            throw new DomainException("INVALID_STATUS", $"Operation not allowed in status {current}.", new Dictionary<string, object?> { ["status"] = current.ToString() });
        }
    }
}
