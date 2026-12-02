namespace MedicalDentaire.Domain;

/// <summary>A business rule was violated. Mapped to HTTP 400 with a stable machine-readable <see cref="Code"/>.</summary>
public class DomainException(string code, string message) : Exception(message)
{
    public string Code { get; } = code;
}

public sealed class NotFoundException(string entity, object id)
    : DomainException("NOT_FOUND", $"{entity} '{id}' was not found.");

public sealed class ConflictException(string code, string message) : DomainException(code, message);

public sealed class ForbiddenException(string message) : DomainException("FORBIDDEN", message);
