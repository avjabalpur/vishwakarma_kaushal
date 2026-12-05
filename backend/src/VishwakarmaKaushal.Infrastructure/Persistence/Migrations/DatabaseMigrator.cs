using System.Text.RegularExpressions;
using FluentMigrator.Runner;
using FluentMigrator.Runner.VersionTableInfo;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;
using VishwakarmaKaushal.Infrastructure.Persistence.Seeding;

namespace VishwakarmaKaushal.Infrastructure.Persistence.Migrations;

/// <summary>
/// Applies pending migrations at API startup.
/// Only one instance migrates at a time (PostgreSQL advisory lock); if a migration fails, startup fails.
/// </summary>
public sealed partial class DatabaseMigrator(
    DatabaseConnectionStrings connectionStrings,
    IOptions<DatabaseOptions> options,
    DevelopmentDataSeeder seeder,
    IHostEnvironment environment,
    ILoggerFactory loggerFactory,
    TimeProvider timeProvider)
{
    // Fixed key shared by every API instance; any constant works as long as nothing else uses it.
    private const long AdvisoryLockKey = 7_526_202_612_050;
    private static readonly TimeSpan LockRetryDelay = TimeSpan.FromSeconds(2);

    private readonly ILogger _logger = loggerFactory.CreateLogger<DatabaseMigrator>();

    public async Task MigrateAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (settings.SeedDevelopmentData && environment.IsProduction())
        {
            throw new InvalidOperationException(
                "Database:SeedDevelopmentData is enabled in Production. Development seed data (including a test admin) must never reach a real environment.");
        }

        if (!settings.MigrateOnStartup)
        {
            LogMigrationsDisabled(_logger);
            return;
        }

        if (settings.CreateDatabaseIfMissing)
        {
            await EnsureDatabaseExistsAsync(cancellationToken).ConfigureAwait(false);
        }

        await using var lockConnection = new NpgsqlConnection(connectionStrings.Migrations);
        await lockConnection.OpenAsync(cancellationToken).ConfigureAwait(false);
        await AcquireLockAsync(lockConnection, TimeSpan.FromSeconds(settings.MigrationLockTimeoutSeconds), cancellationToken)
            .ConfigureAwait(false);

        try
        {
            RunFluentMigrator();

            if (settings.SeedDevelopmentData)
            {
                await seeder.SeedAsync(connectionStrings.Migrations, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            await using var unlock = new NpgsqlCommand("SELECT pg_advisory_unlock(@key)", lockConnection);
            unlock.Parameters.AddWithValue("key", AdvisoryLockKey);
            await unlock.ExecuteScalarAsync(CancellationToken.None).ConfigureAwait(false);
        }
    }

    private void RunFluentMigrator()
    {
        // A small, dedicated container so the runner uses the migrations connection string
        // and never leaks into the application's services.
        using var services = new ServiceCollection()
            .AddSingleton(loggerFactory)
            .AddLogging()
            .AddFluentMigratorCore()
            .ConfigureRunner(runner => runner
                .AddPostgres()
                .WithGlobalConnectionString(connectionStrings.Migrations)
                .ScanIn(typeof(DatabaseMigrator).Assembly).For.All())
            .AddScoped<IVersionTableMetaData, SchemaMigrationsTable>()
            .BuildServiceProvider(validateScopes: false);

        using var scope = services.CreateScope();
        var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();

        if (!runner.HasMigrationsToApplyUp())
        {
            LogUpToDate(_logger);
            return;
        }

        LogApplying(_logger);
        runner.MigrateUp();
        LogApplied(_logger);
    }

    private async Task AcquireLockAsync(NpgsqlConnection connection, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var deadline = timeProvider.GetUtcNow() + timeout;
        await using var command = new NpgsqlCommand("SELECT pg_try_advisory_lock(@key)", connection);
        command.Parameters.AddWithValue("key", AdvisoryLockKey);

        while (true)
        {
            if (await command.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is true)
            {
                return;
            }

            if (timeProvider.GetUtcNow() >= deadline)
            {
                throw new TimeoutException(
                    $"Another instance has been holding the migration lock for more than {timeout.TotalSeconds:0} seconds.");
            }

            LogWaitingForLock(_logger);
            await Task.Delay(LockRetryDelay, timeProvider, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task EnsureDatabaseExistsAsync(CancellationToken cancellationToken)
    {
        var builder = new NpgsqlConnectionStringBuilder(connectionStrings.Migrations);
        var databaseName = builder.Database
            ?? throw new InvalidOperationException("The migrations connection string has no Database.");

        // The name is used as an identifier in CREATE DATABASE, so only allow a safe character set.
        if (!SafeDatabaseName().IsMatch(databaseName))
        {
            throw new InvalidOperationException($"Database name '{databaseName}' must match {SafeDatabaseName()}.");
        }

        builder.Database = "postgres";
        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var exists = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @name", connection);
        exists.Parameters.AddWithValue("name", databaseName);
        if (await exists.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false) is not null)
        {
            return;
        }

        await using var create = new NpgsqlCommand(
            $"CREATE DATABASE \"{databaseName}\" ENCODING 'UTF8' TEMPLATE template0", connection);
        try
        {
            await create.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            LogDatabaseCreated(_logger, databaseName);
        }
        catch (PostgresException ex) when (ex.SqlState is PostgresErrorCodes.DuplicateDatabase or PostgresErrorCodes.UniqueViolation)
        {
            // Another instance created it at the same moment; that is the outcome we wanted.
        }
    }

    [GeneratedRegex("^[a-z][a-z0-9_]{0,62}$")]
    private static partial Regex SafeDatabaseName();

    [LoggerMessage(Level = LogLevel.Information, Message = "Database migrations on startup are disabled (Database:MigrateOnStartup = false).")]
    private static partial void LogMigrationsDisabled(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database schema is up to date.")]
    private static partial void LogUpToDate(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Applying pending database migrations.")]
    private static partial void LogApplying(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Database migrations applied.")]
    private static partial void LogApplied(ILogger logger);

    [LoggerMessage(Level = LogLevel.Information, Message = "Waiting for another instance to finish migrating.")]
    private static partial void LogWaitingForLock(ILogger logger);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Created missing database {DatabaseName}.")]
    private static partial void LogDatabaseCreated(ILogger logger, string databaseName);
}
