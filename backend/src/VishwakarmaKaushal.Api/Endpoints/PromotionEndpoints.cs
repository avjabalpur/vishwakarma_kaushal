using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Promotions;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>Send every field. TargetPath: a page of this site such as /services. Empty dates: from now / no end.</summary>
public sealed record PromoLinkRequest(string? Name, string? TargetPath, bool? IsActive = null, DateTimeOffset? StartsAt = null, DateTimeOffset? EndsAt = null);

/// <summary>Promotion QR codes: the scan redirect lookup, and the admin screen to manage codes.</summary>
internal static class PromotionEndpoints
{
    public static RouteGroupBuilder MapPromotionEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/promo-links/{code}/scan", async Task<Results<Ok<PromoLinkTarget>, ProblemHttpResult>> (string code, PromoLinkCommands c, HttpContext http, CancellationToken ct) =>
                Respond(await c.ScanAsync(code, ct), http))
            .WithTags("Promotions")
            .AllowAnonymous()
            .WithSummary("Where a scanned QR code points now; counts one scan for today. 404 promotions.unavailable when unknown, "
                + "paused, not started or ended (the website then opens the homepage).");

        var admin = api.MapGroup("/admin/promo-links").WithTags("Admin: promotions");

        admin.MapGet("/", (PromoLinkQueries q, CancellationToken ct) => q.ListAsync(ct))
            .RequirePermission(Permissions.PromotionsManage)
            .WithSummary("Every QR code, newest first, with total scans, scans in the last 30 days and the last scan day.");

        admin.MapGet("/{id:guid}/scans", async Task<Results<Ok<PromoLinkDay[]>, ProblemHttpResult>> (Guid id, PromoLinkQueries q, HttpContext http, CancellationToken ct) =>
                Respond(await q.GetDailyScansAsync(id, ct), http))
            .RequirePermission(Permissions.PromotionsManage)
            .WithSummary("Scans per day for the last 30 days (India time), days without scans included.");

        admin.MapPost("/", async Task<Results<Ok<CreatedIdResponse>, ProblemHttpResult>> (PromoLinkRequest body, PromoLinkCommands c, HttpContext http, CancellationToken ct) =>
            {
                var result = await c.CreateAsync(ToInput(body), ct);
                return result.IsSuccess ? TypedResults.Ok(new CreatedIdResponse(result.Value)) : result.Error!.ToProblem(http);
            })
            .RequirePermission(Permissions.PromotionsManage)
            .WithSummary("Creates a QR code with a new random 6-character code.");

        admin.MapPut("/{id:guid}", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, PromoLinkRequest body, PromoLinkCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.UpdateAsync(id, ToInput(body), ct), http))
            .RequirePermission(Permissions.PromotionsManage)
            .WithSummary("Changes name, target page, dates or on/off. The code itself never changes.");

        return api;
    }

    private static PromoLinkInput ToInput(PromoLinkRequest b) => new(b.Name, b.TargetPath, b.IsActive, b.StartsAt, b.EndsAt);
}
