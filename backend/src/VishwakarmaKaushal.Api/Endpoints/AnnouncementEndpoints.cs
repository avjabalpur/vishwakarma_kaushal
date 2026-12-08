using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Announcements;
using VishwakarmaKaushal.Application.Auth;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>
/// Send every field. Tone: info, offer or warning. Audience: everyone, guests, customers or providers. LinkPath: a page of
/// this site such as /services. Hindi fields are optional (English is shown instead).
/// </summary>
public sealed record AnnouncementRequest(
    string? TitleEn,
    string? TitleHi = null,
    string? BodyEn = null,
    string? BodyHi = null,
    string? LinkPath = null,
    string? LinkLabelEn = null,
    string? LinkLabelHi = null,
    string? Tone = null,
    string? Audience = null,
    Guid? RegionId = null,
    DateTimeOffset? StartsAt = null,
    DateTimeOffset? EndsAt = null,
    int? Priority = null,
    bool? IsDismissible = null,
    bool? IsActive = null);

/// <summary>Announcements: what the apps show now, and the admin screen to manage them.</summary>
internal static class AnnouncementEndpoints
{
    public static RouteGroupBuilder MapAnnouncementEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/announcements", (string? surface, Guid? regionId, AnnouncementQueries q, CancellationToken ct) =>
                q.GetActiveAsync(surface, regionId, ct))
            .WithTags("Announcements")
            .AllowAnonymous()
            .WithSummary("Announcements running now. surface: site (default: everyone, guests, customers) or provider (everyone, providers). "
                + "regionId: also those for that city. Highest priority first.");

        var admin = api.MapGroup("/admin/announcements").WithTags("Admin: announcements");

        admin.MapGet("/", (AnnouncementQueries q, CancellationToken ct) => q.ListAsync(ct))
            .RequirePermission(Permissions.AnnouncementsManage)
            .WithSummary("Every announcement, also scheduled, ended and switched off ones.");

        admin.MapPost("/", async Task<Results<Ok<CreatedIdResponse>, ProblemHttpResult>> (AnnouncementRequest body, AnnouncementCommands c, HttpContext http, CancellationToken ct) =>
            {
                var result = await c.CreateAsync(ToInput(body), ct);
                return result.IsSuccess ? TypedResults.Ok(new CreatedIdResponse(result.Value)) : result.Error!.ToProblem(http);
            })
            .RequirePermission(Permissions.AnnouncementsManage);

        admin.MapPut("/{id:guid}", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, AnnouncementRequest body, AnnouncementCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.UpdateAsync(id, ToInput(body), ct), http))
            .RequirePermission(Permissions.AnnouncementsManage)
            .WithSummary("Replaces every field. Switch off with IsActive false.");

        return api;
    }

    private static AnnouncementInput ToInput(AnnouncementRequest b) => new(b.TitleEn, b.TitleHi, b.BodyEn, b.BodyHi, b.LinkPath, b.LinkLabelEn,
        b.LinkLabelHi, b.Tone, b.Audience, b.RegionId, b.StartsAt, b.EndsAt, b.Priority, b.IsDismissible, b.IsActive);
}
