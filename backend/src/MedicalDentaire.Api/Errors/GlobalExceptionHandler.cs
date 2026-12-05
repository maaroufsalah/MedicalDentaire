using FluentValidation;
using MedicalDentaire.Domain;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MedicalDentaire.Api.Errors;

/// <summary>Single place translating exceptions into RFC 7807 responses with a stable "code".</summary>
internal sealed partial class GlobalExceptionHandler(IProblemDetailsService problemDetails, ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        var (status, code, message, errors) = Map(exception);
        if (status >= 500) LogUnhandled(logger, exception, httpContext.Request.Method, httpContext.Request.Path);

        var problem = errors is null ? new ProblemDetails() : new HttpValidationProblemDetails(errors);
        problem.Status = status;
        problem.Title = ReasonPhrase(status);
        problem.Detail = message;
        problem.Extensions["code"] = code;
        if (exception is ValidationException validation) problem.Extensions["errorCodes"] = FieldErrorCodes(validation);
        if (exception is DomainException { Params: { Count: > 0 } parameters }) problem.Extensions["params"] = parameters;
        httpContext.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = httpContext, ProblemDetails = problem, Exception = exception });
    }

    internal static (int Status, string Code, string Message, IDictionary<string, string[]>? Errors) Map(Exception exception) => exception switch
    {
        ValidationException v => (400, "VALIDATION_FAILED", v.Errors.FirstOrDefault()?.ErrorMessage ?? "Validation failed",
            v.Errors.GroupBy(e => CamelPath(e.PropertyName)).ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).Distinct().ToArray())),
        NotFoundException n => (404, n.Code, n.Message, null),
        ConflictException c => (409, c.Code, c.Message, null),
        ForbiddenException f => (403, f.Code, f.Message, null),
        DomainException d when d.Code is "INVALID_CREDENTIALS" or "SESSION_EXPIRED" => (401, d.Code, d.Message, null),
        DomainException d when d.Code is "TOO_MANY_ATTEMPTS" => (429, d.Code, d.Message, null),
        DomainException d => (400, d.Code, d.Message, null),
        DbUpdateConcurrencyException => (409, "CONCURRENT_UPDATE", "This record was modified by someone else. Reload and try again.", null),
        // Two cashiers opening the same register at once: the partial unique index is the last guard (D41).
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_cash_sessions_tenant_id_cash_register_id" } } =>
            (409, "CASH_SESSION_OPEN", "A session is already open on this register.", null),
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg } =>
            (409, "DUPLICATE", $"This value already exists ({pg.ConstraintName}).", null),
        // A written reference that does not exist for this tenant: the composite (tenant_id, id) foreign keys refuse an id
        // of another tenant exactly like an unknown one, so it answers like any other unknown record (CORE-03).
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation, Detail: { } detail } }
            when detail.Contains("is not present in table", StringComparison.Ordinal) =>
            (404, "REFERENCE_NOT_FOUND", "A referenced record was not found.", null),
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } =>
            (409, "IN_USE", "This record is referenced by other data.", null),
        BadHttpRequestException b => (b.StatusCode, "BAD_REQUEST", "Invalid request body.", null),
        _ => (500, "INTERNAL", "An unexpected error occurred.", null),
    };

    /// <summary>
    /// Per field, the stable code of each failed rule and its parameters, so the UI can translate the message.
    /// Rules with an explicit error code keep it; built-in rules get a generic code from their kind.
    /// </summary>
    internal static IDictionary<string, FieldError[]> FieldErrorCodes(ValidationException exception) =>
        exception.Errors.GroupBy(e => CamelPath(e.PropertyName))
            .ToDictionary(g => g.Key, g => g.Select(ToFieldError).DistinctBy(e => e.Code).ToArray());

    private static FieldError ToFieldError(FluentValidation.Results.ValidationFailure failure)
    {
        var values = failure.FormattedMessagePlaceholderValues ?? new Dictionary<string, object>();
        object? Value(string key) => values.TryGetValue(key, out var v) ? Plain(v) : null;
        Dictionary<string, object?>? With(params (string Name, string Key)[] keys) =>
            keys.Where(k => values.ContainsKey(k.Key)).ToDictionary(k => k.Name, k => Value(k.Key)) is { Count: > 0 } d ? d : null;

        return failure.ErrorCode switch
        {
            "NotEmptyValidator" or "NotNullValidator" => new("REQUIRED", null),
            "MaximumLengthValidator" => new("MAX_LENGTH", With(("max", "MaxLength"))),
            "MinimumLengthValidator" => new("MIN_LENGTH", With(("min", "MinLength"))),
            "LengthValidator" or "ExactLengthValidator" => new("LENGTH", With(("min", "MinLength"), ("max", "MaxLength"))),
            "GreaterThanValidator" => new("MUST_BE_GREATER_THAN", With(("value", "ComparisonValue"))),
            "GreaterThanOrEqualValidator" => new("MUST_BE_AT_LEAST", With(("value", "ComparisonValue"))),
            "LessThanValidator" => new("MUST_BE_LESS_THAN", With(("value", "ComparisonValue"))),
            "LessThanOrEqualValidator" => new("MUST_BE_AT_MOST", With(("value", "ComparisonValue"))),
            "InclusiveBetweenValidator" or "ExclusiveBetweenValidator" => new("OUT_OF_RANGE", With(("from", "From"), ("to", "To"))),
            "NotEqualValidator" => new("MUST_DIFFER", With(("value", "ComparisonValue"))),
            "EmailValidator" => new("INVALID_EMAIL", null),
            "RegularExpressionValidator" => new("INVALID_FORMAT", null),
            "EnumValidator" or "PredicateValidator" or "AsyncPredicateValidator" or null or "" => new("INVALID_VALUE", null),
            var custom when custom.EndsWith("Validator", StringComparison.Ordinal) => new("INVALID_VALUE", null),
            var custom => new(custom, failure.AttemptedValue is string or decimal or int or long ? new Dictionary<string, object?> { ["value"] = failure.AttemptedValue } : null),
        };
    }

    private static object? Plain(object? value) => value switch
    {
        DateOnly d => d.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
        DateTime d => d.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
        null or string or bool or int or long or decimal or double => value,
        _ => value.ToString(),
    };

    internal sealed record FieldError(string Code, IReadOnlyDictionary<string, object?>? Params);

    private static string CamelPath(string name) =>
        string.Join('.', name.Split('.').Select(s => s.Length == 0 ? s : char.ToLowerInvariant(s[0]) + s[1..]));

    private static string ReasonPhrase(int status) => Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception on {Method} {Path}")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string method, string path);
}
