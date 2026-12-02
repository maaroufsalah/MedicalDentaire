using System.Collections.Concurrent;
using System.Diagnostics;
using FluentValidation;
using MedicalDentaire.Application.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace MedicalDentaire.Application.Messaging;

/// <summary>
/// In-house replacement for a mediator library. Resolves the handler from DI and applies the
/// cross-cutting steps in a fixed order: logging → validation → transaction (commands only).
/// Keeping the pipeline explicit here (rather than generic decorators) makes the order obvious
/// and avoids reflection-heavy registration.
/// </summary>
internal sealed partial class Dispatcher(IServiceProvider services, IUnitOfWork unitOfWork, ILogger<Dispatcher> logger) : IDispatcher
{
    // One small typed invoker per request type, built once, so the hot path has no reflection.
    private static readonly ConcurrentDictionary<Type, object> Invokers = new();

    public async Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        var invoker = (Invoker<TResult>)Invokers.GetOrAdd(command.GetType(),
            t => Activator.CreateInstance(typeof(CommandInvoker<,>).MakeGenericType(t, typeof(TResult)))!);

        return await Run(command, async () =>
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
            var result = await invoker.Invoke(services, command, cancellationToken);
            if (transaction is not null)
            {
                await transaction.CommitAsync(cancellationToken);
            }

            return result;
        }, cancellationToken);
    }

    public async Task<TResult> Query<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var invoker = (Invoker<TResult>)Invokers.GetOrAdd(query.GetType(),
            t => Activator.CreateInstance(typeof(QueryInvoker<,>).MakeGenericType(t, typeof(TResult)))!);
        return await Run(query, () => invoker.Invoke(services, query, cancellationToken), cancellationToken);
    }

    private abstract class Invoker<TResult>
    {
        public abstract Task<TResult> Invoke(IServiceProvider services, object request, CancellationToken cancellationToken);
    }

    private sealed class CommandInvoker<TCommand, TResult> : Invoker<TResult> where TCommand : ICommand<TResult>
    {
        public override Task<TResult> Invoke(IServiceProvider services, object request, CancellationToken cancellationToken) =>
            services.GetRequiredService<ICommandHandler<TCommand, TResult>>().Handle((TCommand)request, cancellationToken);
    }

    private sealed class QueryInvoker<TQuery, TResult> : Invoker<TResult> where TQuery : IQuery<TResult>
    {
        public override Task<TResult> Invoke(IServiceProvider services, object request, CancellationToken cancellationToken) =>
            services.GetRequiredService<IQueryHandler<TQuery, TResult>>().Handle((TQuery)request, cancellationToken);
    }

    private async Task<TResult> Run<TResult>(object request, Func<Task<TResult>> next, CancellationToken cancellationToken)
    {
        var name = request.GetType().Name;
        await ValidateAsync(request, cancellationToken);
        var started = Stopwatch.GetTimestamp();
        try
        {
            var result = await next();
            LogHandled(logger, name, Stopwatch.GetElapsedTime(started).TotalMilliseconds);
            return result;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogFailed(logger, name, ex.GetType().Name);
            throw;
        }
    }

    private async Task ValidateAsync(object request, CancellationToken cancellationToken)
    {
        var validatorType = typeof(IValidator<>).MakeGenericType(request.GetType());
        var validators = services.GetServices(validatorType).Cast<IValidator>().ToList();
        if (validators.Count == 0) return;

        var context = new ValidationContext<object>(request);
        var failures = new List<FluentValidation.Results.ValidationFailure>();
        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(context, cancellationToken);
            failures.AddRange(result.Errors);
        }

        if (failures.Count > 0) throw new ValidationException(failures);
    }

    [LoggerMessage(Level = LogLevel.Debug, Message = "Handled {Request} in {ElapsedMs} ms")]
    private static partial void LogHandled(ILogger logger, string request, double elapsedMs);

    [LoggerMessage(Level = LogLevel.Information, Message = "{Request} failed with {Error}")]
    private static partial void LogFailed(ILogger logger, string request, string error);
}
