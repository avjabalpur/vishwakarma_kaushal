using System.Text.Json;
using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Settings;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>Value must match the setting's type (true/false, a whole number, or text). Version is the one the admin loaded.</summary>
public sealed record UpdateSettingRequest(JsonElement Value, int Version);

public sealed record ResetSettingRequest(int Version);

/// <summary>Platform settings: public values for everyone, and the admin screen to change them.</summary>
internal static class SettingsEndpoints
{
    public static RouteGroupBuilder MapSettingsEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/settings", (AppSettingQueries q, CancellationToken ct) => q.GetPublicAsync(ct))
            .WithTags("Settings")
            .AllowAnonymous()
            .WithSummary("Public platform settings by key (e.g. provider.joining_fee.enabled). Internal settings are never included.");

        var admin = api.MapGroup("/admin/settings").WithTags("Admin: settings");

        admin.MapGet("/", (AppSettingQueries q, CancellationToken ct) => q.ListAsync(ct))
            .RequirePermission(Permissions.SettingsView)
            .WithSummary("Every setting with its type, limits, default, labels and last change.");

        admin.MapPut("/{key}", async Task<Results<NoContent, ProblemHttpResult>> (string key, UpdateSettingRequest body, AppSettingCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.UpdateAsync(key, body.Value, body.Version, ct), http))
            .RequirePermission(Permissions.SettingsManage)
            .WithSummary("Change a value. 409 settings.changed when someone else saved first.");

        admin.MapPost("/{key}/reset", async Task<Results<NoContent, ProblemHttpResult>> (string key, ResetSettingRequest body, AppSettingCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.ResetAsync(key, body.Version, ct), http))
            .RequirePermission(Permissions.SettingsManage)
            .WithSummary("Restore the default value.");

        return api;
    }
}
