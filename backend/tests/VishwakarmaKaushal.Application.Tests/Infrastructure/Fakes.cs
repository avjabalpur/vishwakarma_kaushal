using System.Text.Json;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Settings;

namespace VishwakarmaKaushal.Application.Tests.Infrastructure;

public sealed class FixedClock(DateTimeOffset now) : IClock
{
    public DateTimeOffset UtcNow { get; set; } = now;
}

/// <summary>Counts the transactions that were started and committed.</summary>
public sealed class FakeUnitOfWork : IUnitOfWork
{
    public int Started { get; private set; }

    public int Committed { get; private set; }

    public Task<ITransactionScope> BeginAsync(CancellationToken cancellationToken)
    {
        Started++;
        return Task.FromResult<ITransactionScope>(new Scope(this));
    }

    private sealed class Scope(FakeUnitOfWork owner) : ITransactionScope
    {
        public Task CommitAsync(CancellationToken cancellationToken)
        {
            owner.Committed++;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}

/// <summary>Settings from a dictionary; like the real one, an unknown key throws.</summary>
public sealed class FakeSettings(Dictionary<string, object> values) : IAppSettings
{
    public Task<bool> GetBooleanAsync(string key, CancellationToken cancellationToken) => Task.FromResult((bool)values[key]);

    public Task<long> GetInt64Async(string key, CancellationToken cancellationToken) => Task.FromResult((long)values[key]);

    public Task<string> GetTextAsync(string key, CancellationToken cancellationToken) => Task.FromResult((string)values[key]);

    public Task<IReadOnlyDictionary<string, JsonElement>> GetPublicAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task InvalidateAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
