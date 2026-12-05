namespace VishwakarmaKaushal.Application.Common.Abstractions;

/// <summary>Groups several repository writes into one database transaction.</summary>
public interface IUnitOfWork
{
    /// <summary>Starts a transaction. Disposing without <see cref="ITransactionScope.CommitAsync"/> rolls it back.</summary>
    Task<ITransactionScope> BeginAsync(CancellationToken cancellationToken);
}

public interface ITransactionScope : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken);
}
