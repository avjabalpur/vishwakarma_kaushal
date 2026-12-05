using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using VishwakarmaKaushal.Infrastructure;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>
/// /health        liveness: the process is running (no external checks).
/// /health/ready  readiness: database reachable and no pending migrations. 200 when healthy, 503 otherwise.
/// </summary>
internal static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            Predicate = _ => false,
            ResponseWriter = WriteAsync,
        });

        app.MapHealthChecks("/health/ready", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(DependencyInjection.ReadinessTag),
            ResponseWriter = WriteAsync,
        });

        return app;
    }

    private static Task WriteAsync(HttpContext context, HealthReport report)
    {
        // Exception details only in Development; never connection strings or host names.
        var showErrors = context.RequestServices.GetRequiredService<IHostEnvironment>().IsDevelopment();

        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.Headers.CacheControl = "no-store";

        var body = new
        {
            status = report.Status.ToString(),
            totalDurationMs = (int)report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.ToDictionary(
                entry => entry.Key,
                entry => new
                {
                    status = entry.Value.Status.ToString(),
                    durationMs = (int)entry.Value.Duration.TotalMilliseconds,
                    description = entry.Value.Status == HealthStatus.Healthy ? null : entry.Value.Description,
                    error = showErrors ? entry.Value.Exception?.Message : null,
                    data = entry.Value.Data.Count == 0 ? null : entry.Value.Data,
                }),
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };
}
