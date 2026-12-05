using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace VishwakarmaKaushal.IntegrationTests.Infrastructure;

/// <summary>
/// Hosts the real API against the local test database (vishwakarma_kaushal_test), never the dev database.
/// Override with the VK_TEST_DATABASE environment variable (e.g. in CI).
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string DefaultConnectionString =
        "Host=localhost;Port=5432;Database=vishwakarma_kaushal_test;Username=postgres;Password=postgress";

    public static string ConnectionString =>
        Environment.GetEnvironmentVariable("VK_TEST_DATABASE") is { Length: > 0 } value ? value : DefaultConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:Database", ConnectionString);
        builder.UseSetting("ConnectionStrings:Migrations", ConnectionString);
        builder.UseSetting("Database:CreateDatabaseIfMissing", "true");
    }
}
