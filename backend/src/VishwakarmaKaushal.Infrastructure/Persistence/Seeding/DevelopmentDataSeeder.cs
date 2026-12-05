using Microsoft.Extensions.Logging;
using Npgsql;

namespace VishwakarmaKaushal.Infrastructure.Persistence.Seeding;

/// <summary>
/// Runs the development seed scripts (backend/database/seeds/*.sql, embedded at build time) in file-name order,
/// in one transaction. Scripts must be idempotent: they run on every start.
/// </summary>
public sealed partial class DevelopmentDataSeeder(ILogger<DevelopmentDataSeeder> logger)
{
    private const string ResourcePrefix = "VishwakarmaKaushal.Seeds.";

    public async Task SeedAsync(string connectionString, CancellationToken cancellationToken)
    {
        var assembly = typeof(DevelopmentDataSeeder).Assembly;
        var scripts = assembly.GetManifestResourceNames()
            .Where(name => name.StartsWith(ResourcePrefix, StringComparison.Ordinal))
            .Order(StringComparer.Ordinal)
            .ToArray();

        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);

        foreach (var script in scripts)
        {
            await using var stream = assembly.GetManifestResourceStream(script)
                ?? throw new InvalidOperationException($"Seed script {script} could not be read.");
            using var reader = new StreamReader(stream);
            var sql = await reader.ReadToEndAsync(cancellationToken).ConfigureAwait(false);

            await using var command = new NpgsqlCommand(sql, connection, transaction);
            await command.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            LogScriptApplied(logger, script[ResourcePrefix.Length..]);
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Development seed applied: {Script}")]
    private static partial void LogScriptApplied(ILogger logger, string script);
}
