using System.Net;
using System.Text.Json;
using VishwakarmaKaushal.IntegrationTests.Infrastructure;

namespace VishwakarmaKaushal.IntegrationTests.Health;

public sealed class HealthEndpointTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Liveness_returns_healthy()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Readiness_reports_database_and_migrations_healthy_after_startup()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(new Uri("/health/ready", UriKind.Relative), TestContext.Current.CancellationToken);
        var json = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);

        Assert.True(response.StatusCode == HttpStatusCode.OK, json);
        using var document = JsonDocument.Parse(json);
        var checks = document.RootElement.GetProperty("checks");
        Assert.Equal("Healthy", checks.GetProperty("database").GetProperty("status").GetString());
        var migrations = checks.GetProperty("migrations");
        Assert.Equal("Healthy", migrations.GetProperty("status").GetString());
        Assert.Equal(0, migrations.GetProperty("data").GetProperty("pending").GetInt32());
    }
}
