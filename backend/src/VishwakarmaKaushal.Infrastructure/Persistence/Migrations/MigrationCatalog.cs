using System.Reflection;
using FluentMigrator;

namespace VishwakarmaKaushal.Infrastructure.Persistence.Migrations;

/// <summary>The migration versions compiled into this build, in run order.</summary>
public sealed class MigrationCatalog
{
    public MigrationCatalog()
    {
        Versions = typeof(MigrationCatalog).Assembly
            .GetTypes()
            .Select(type => type.GetCustomAttribute<MigrationAttribute>())
            .OfType<MigrationAttribute>()
            .Select(attribute => attribute.Version)
            .Order()
            .ToArray();
    }

    public IReadOnlyList<long> Versions { get; }

    public long Latest => Versions.Count == 0 ? 0 : Versions[^1];
}
