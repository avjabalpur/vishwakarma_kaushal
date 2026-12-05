using Npgsql;
using VishwakarmaKaushal.Application.Common.Abstractions;

namespace VishwakarmaKaushal.Infrastructure.Persistence;

/// <summary>
/// One database connection per request (opened on first use) plus the optional current transaction.
/// Repositories run their SQL on <see cref="GetConnectionAsync"/> with <see cref="Transaction"/>.
/// </summary>
public sealed class DbSession(NpgsqlDataSource dataSource) : IUnitOfWork, IAsyncDisposable
{
    private NpgsqlConnection? _connection;

    public NpgsqlTransaction? Transaction { get; private set; }

    public async ValueTask<NpgsqlConnection> GetConnectionAsync(CancellationToken cancellationToken)
    {
        _connection ??= await dataSource.OpenConnectionAsync(cancellationToken).ConfigureAwait(false);
        return _connection;
    }

    public async Task<ITransactionScope> BeginAsync(CancellationToken cancellationToken)
    {
        if (Transaction is not null)
        {
            throw new InvalidOperationException("A transaction is already active in this request.");
        }

        var connection = await GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        Transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
        return new Scope(this);
    }

    public async ValueTask DisposeAsync()
    {
        await EndTransactionAsync().ConfigureAwait(false);
        if (_connection is not null)
        {
            await _connection.DisposeAsync().ConfigureAwait(false);
            _connection = null;
        }
    }

    private async ValueTask EndTransactionAsync()
    {
        if (Transaction is not null)
        {
            await Transaction.DisposeAsync().ConfigureAwait(false); // rolls back if not committed
            Transaction = null;
        }
    }

    private sealed class Scope(DbSession session) : ITransactionScope
    {
        public async Task CommitAsync(CancellationToken cancellationToken)
        {
            var transaction = session.Transaction ?? throw new InvalidOperationException("No active transaction.");
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            await session.EndTransactionAsync().ConfigureAwait(false);
        }

        public ValueTask DisposeAsync() => session.EndTransactionAsync();
    }
}
