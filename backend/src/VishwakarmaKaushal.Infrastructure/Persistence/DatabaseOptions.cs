namespace VishwakarmaKaushal.Infrastructure.Persistence;

/// <summary>Settings from the "Database" configuration section.</summary>
public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    /// <summary>Apply pending migrations when the API starts (default true).</summary>
    public bool MigrateOnStartup { get; init; } = true;

    /// <summary>Create the database if it does not exist. Intended for local development only.</summary>
    public bool CreateDatabaseIfMissing { get; init; }

    /// <summary>
    /// Run the development seed scripts (backend/database/seeds) after migrations, on every start.
    /// Development only: startup fails if this is enabled in Production.
    /// </summary>
    public bool SeedDevelopmentData { get; init; }

    /// <summary>How long a starting instance waits for another instance to finish migrating.</summary>
    public int MigrationLockTimeoutSeconds { get; init; } = 300;
}
