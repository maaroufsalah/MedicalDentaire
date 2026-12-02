namespace MedicalDentaire.Application.Messaging;

/// <summary>Marker for write operations: they run inside a transaction and go through the domain.</summary>
public interface ICommand<TResult>;

/// <summary>Marker for read operations: no transaction, AsNoTracking projections to DTOs.</summary>
public interface IQuery<TResult>;

public interface ICommandHandler<in TCommand, TResult> where TCommand : ICommand<TResult>
{
    Task<TResult> Handle(TCommand command, CancellationToken cancellationToken);
}

public interface IQueryHandler<in TQuery, TResult> where TQuery : IQuery<TResult>
{
    Task<TResult> Handle(TQuery query, CancellationToken cancellationToken);
}

/// <summary>Unit result for commands that return nothing.</summary>
public readonly record struct Unit
{
    public static readonly Unit Value;
}

public interface IDispatcher
{
    Task<TResult> Send<TResult>(ICommand<TResult> command, CancellationToken cancellationToken = default);

    Task<TResult> Query<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default);
}
