using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using VishwakarmaKaushal.Infrastructure.Persistence.Migrations;

namespace VishwakarmaKaushal.Infrastructure.Persistence.Health;

/// <summary>Healthy when every migration in this build has been applied.</summary>
public sealed class MigrationHealthCheck(MigrationStatusProvider statusProvider) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var status = await statusProvider.GetAsync(cancellationToken).ConfigureAwait(false);
            var data = new Dictionary<string, object>
            {
                ["applied"] = status.Applied,
                ["pending"] = status.Pending,
                ["latest"] = status.LatestApplied,
            };

            return status.Pending == 0
                ? HealthCheckResult.Healthy(data: data)
                : HealthCheckResult.Unhealthy($"{status.Pending} migration(s) pending.", data: data);
        }
        catch (Exception ex) when (ex is NpgsqlException or OperationCanceledException or TimeoutException)
        {
            return HealthCheckResult.Unhealthy("Migration status could not be read.", ex);
        }
    }
}
