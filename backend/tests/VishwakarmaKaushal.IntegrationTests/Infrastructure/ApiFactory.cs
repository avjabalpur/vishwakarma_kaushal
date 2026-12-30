using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using VishwakarmaKaushal.Application.Common.Abstractions;

[assembly: AssemblyFixture(typeof(VishwakarmaKaushal.IntegrationTests.Infrastructure.ApiFactory))]
// One API and one database for the whole run: tests that change a setting or the clock must not overlap others.
[assembly: Xunit.v3.Parallelization(Mode = Xunit.Sdk.ParallelMode.None)]

namespace VishwakarmaKaushal.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real API against the local test database (vishwakarma_kaushal_test), never the dev database.
/// Override with the VK_TEST_DATABASE environment variable (e.g. in CI). The database is dropped and created again at
/// the start of every run, so its name must end with "_test". Uploads go to a temporary folder.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string DefaultConnectionString =
        "Host=localhost;Port=5432;Database=vishwakarma_kaushal_test;Username=postgres;Password=postgress";

    private readonly string _uploads = Path.Combine(Path.GetTempPath(), "vk-tests-" + Guid.NewGuid().ToString("N"));

    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("VK_TEST_DATABASE") is { Length: > 0 } value ? value : DefaultConnectionString;

    /// <summary>The API's clock; a test may move it forward.</summary>
    internal TestClock Clock { get; } = new();

    public async ValueTask InitializeAsync()
    {
        var target = new NpgsqlConnectionStringBuilder(ConnectionString);
        var name = target.Database ?? "";
        if (!name.EndsWith("_test", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"The tests delete their database, so its name must end with '_test' (it is '{name}').");
        }

        await using var server = new NpgsqlConnection(new NpgsqlConnectionStringBuilder(ConnectionString) { Database = "postgres", Pooling = false }.ConnectionString);
        await server.OpenAsync();
#pragma warning disable CA2100 // a database name cannot be a parameter; it is quoted
        await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS {new NpgsqlCommandBuilder().QuoteIdentifier(name)} WITH (FORCE)", server);
#pragma warning restore CA2100
        await drop.ExecuteNonQueryAsync();

        _ = Services; // starts the API: creates the database, runs every migration and the development seed
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Database", ConnectionString);
        builder.UseSetting("ConnectionStrings:Migrations", ConnectionString);
        builder.UseSetting("Database:CreateDatabaseIfMissing", "true");
        builder.UseSetting("RateLimiting:OtpRequestsPerMinutePerIp", "100000");
        builder.UseSetting("Storage:LocalPath", _uploads);
        builder.UseSetting("Logging:LogLevel:Default", "Warning");
        builder.UseSetting("Logging:LogLevel:Microsoft.AspNetCore", "Error"); // the test server has no request size limits and warns each time
        builder.ConfigureTestServices(services => services.AddSingleton<IClock>(Clock));
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        if (Directory.Exists(_uploads)) Directory.Delete(_uploads, recursive: true);
    }
}

/// <summary>The real time, moved forward while the returned scope is open. Sign people in first: tokens use the real time.</summary>
internal sealed class TestClock : IClock
{
    private TimeSpan _ahead;

    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow + _ahead;

    public IDisposable MoveForward(TimeSpan by)
    {
        _ahead = by;
        return new Reset(this);
    }

    private sealed class Reset(TestClock clock) : IDisposable
    {
        public void Dispose() => clock._ahead = TimeSpan.Zero;
    }
}
