using Npgsql;

namespace VishwakarmaKaushal.Infrastructure.Persistence.Migrations;

public sealed record MigrationStatus(int Applied, int Pending, long LatestApplied, long LatestKnown);

/// <summary>
/// Compares the migrations in this build with public.schema_migrations.
/// The result is cached briefly so frequent health probes stay cheap.
/// </summary>
public sealed class MigrationStatusProvider(NpgsqlDataSource dataSource, MigrationCatalog catalog, TimeProvider timeProvider)
    : IDisposable
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(10);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private MigrationStatus? _cached;
    private DateTimeOffset _cachedAt;

    public async Task<MigrationStatus> GetAsync(CancellationToken cancellationToken)
    {
        if (_cached is not null && timeProvider.GetUtcNow() - _cachedAt < CacheDuration)
        {
            return _cached;
        }

        await _gate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (_cached is not null && timeProvider.GetUtcNow() - _cachedAt < CacheDuration)
            {
                return _cached;
            }

            var applied = await ReadAppliedVersionsAsync(cancellationToken).ConfigureAwait(false);
            var pending = catalog.Versions.Count(version => !applied.Contains(version));
            _cached = new MigrationStatus(
                Applied: applied.Count,
                Pending: pending,
                LatestApplied: applied.Count == 0 ? 0 : applied.Max(),
                LatestKnown: catalog.Latest);
            _cachedAt = timeProvider.GetUtcNow();
            return _cached;
        }
        finally
        {
            _gate.Release();
        }
    }

    public void Dispose() => _gate.Dispose();

    private async Task<HashSet<long>> ReadAppliedVersionsAsync(CancellationToken cancellationToken)
    {
        var versions = new HashSet<long>();
        await using var command = dataSource.CreateCommand(
            $"SELECT {SchemaMigrationsTable.VersionColumn} FROM {SchemaMigrationsTable.Schema}.{SchemaMigrationsTable.Table}");
        try
        {
            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                versions.Add(reader.GetInt64(0));
            }
        }
        catch (PostgresException ex) when (ex.SqlState == PostgresErrorCodes.UndefinedTable)
        {
            // No migration has ever run: everything is pending.
        }

        return versions;
    }
}
