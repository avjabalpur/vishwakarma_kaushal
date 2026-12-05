using FluentMigrator.Runner.VersionTableInfo;

namespace VishwakarmaKaushal.Infrastructure.Persistence.Migrations;

/// <summary>Stores applied migrations in public.schema_migrations (snake_case, like the rest of the schema).</summary>
public sealed class SchemaMigrationsTable : IVersionTableMetaData
{
    public const string Schema = "public";
    public const string Table = "schema_migrations";
    public const string VersionColumn = "version";

    public bool OwnsSchema => false;

    public string SchemaName => Schema;

    public string TableName => Table;

    public string ColumnName => VersionColumn;

    public string DescriptionColumnName => "description";

    public string UniqueIndexName => "ux_schema_migrations_version";

    public string AppliedOnColumnName => "applied_on";

    public bool CreateWithPrimaryKey => false;
}
