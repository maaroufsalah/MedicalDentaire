namespace MedicalDentaire.Domain;

/// <summary>
/// A business rule was violated. Mapped to HTTP 400 with a stable machine-readable <see cref="Code"/>;
/// <see cref="Params"/> carries the values the translated message needs (SKU, lot, serial…).
/// </summary>
public class DomainException(string code, string message, IReadOnlyDictionary<string, object?>? parameters = null) : Exception(message)
{
    public string Code { get; } = code;

    public IReadOnlyDictionary<string, object?> Params { get; } = parameters ?? new Dictionary<string, object?>();
}

public sealed class NotFoundException(string entity, object id)
    : DomainException("NOT_FOUND", $"{entity} '{id}' was not found.");

public sealed class ConflictException(string code, string message, IReadOnlyDictionary<string, object?>? parameters = null)
    : DomainException(code, message, parameters);

public sealed class ForbiddenException(string message) : DomainException("FORBIDDEN", message);
