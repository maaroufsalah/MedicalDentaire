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
        DomainException d => (400, d.Code, d.Message, null),
        DbUpdateConcurrencyException => (409, "CONCURRENT_UPDATE", "This record was modified by someone else. Reload and try again.", null),
        // Two cashiers opening the same register at once: the partial unique index is the last guard (D41).
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_cash_sessions_tenant_id_cash_register_id" } } =>
            (409, "CASH_SESSION_OPEN", "A session is already open on this register.", null),
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } pg } =>
            (409, "DUPLICATE", $"This value already exists ({pg.ConstraintName}).", null),
        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } } =>
            (409, "IN_USE", "This record is referenced by other data.", null),
        BadHttpRequestException b => (b.StatusCode, "BAD_REQUEST", "Invalid request body.", null),
        _ => (500, "INTERNAL", "An unexpected error occurred.", null),
    };

    private static string CamelPath(string name) =>
        string.Join('.', name.Split('.').Select(s => s.Length == 0 ? s : char.ToLowerInvariant(s[0]) + s[1..]));

    private static string ReasonPhrase(int status) => Microsoft.AspNetCore.WebUtilities.ReasonPhrases.GetReasonPhrase(status);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception on {Method} {Path}")]
    private static partial void LogUnhandled(ILogger logger, Exception exception, string method, string path);
}
