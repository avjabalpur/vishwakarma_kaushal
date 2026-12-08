using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Offers;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>
/// Send every field. DiscountKind percent (PercentOff 1-100, optional MaxDiscountPaise) or flat (FlatOffPaise).
/// Amounts in paise. Empty CategoryId / RegionId: every service / city.
/// </summary>
public sealed record OfferRequest(
    string? NameEn,
    string? NameHi,
    string? DiscountKind,
    int? PercentOff,
    long? FlatOffPaise,
    long? MaxDiscountPaise,
    long? MinBookingPaise,
    int? FirstBookings,
    int? ValidDaysAfterSignup = null,
    Guid? CategoryId = null,
    Guid? RegionId = null,
    DateTimeOffset? StartsAt = null,
    DateTimeOffset? EndsAt = null,
    bool? IsActive = null);

/// <summary>Welcome offers for new customers (admin). Applied by the booking flow.</summary>
internal static class OfferEndpoints
{
    public static RouteGroupBuilder MapOfferEndpoints(this RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin/offers").WithTags("Admin: offers");

        admin.MapGet("/", (OfferCommands c, CancellationToken ct) => c.ListAsync(ct))
            .RequirePermission(Permissions.ReferralsManage)
            .WithSummary("Every welcome offer, newest first.");

        admin.MapPost("/", async Task<Results<Ok<CreatedIdResponse>, ProblemHttpResult>> (OfferRequest b, OfferCommands c, HttpContext http, CancellationToken ct) =>
            {
                var result = await c.CreateAsync(ToInput(b), ct);
                return result.IsSuccess ? TypedResults.Ok(new CreatedIdResponse(result.Value)) : result.Error!.ToProblem(http);
            })
            .RequirePermission(Permissions.ReferralsManage)
            .WithSummary("Creates a welcome offer (off unless IsActive is true).");

        admin.MapPut("/{id:guid}", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, OfferRequest b, OfferCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.UpdateAsync(id, ToInput(b), ct), http))
            .RequirePermission(Permissions.ReferralsManage)
            .WithSummary("Changes a welcome offer.");

        return api;
    }

    private static OfferInput ToInput(OfferRequest b) => new(b.NameEn, b.NameHi, b.DiscountKind, b.PercentOff, b.FlatOffPaise, b.MaxDiscountPaise,
        b.MinBookingPaise, b.FirstBookings, b.ValidDaysAfterSignup, b.CategoryId, b.RegionId, b.StartsAt, b.EndsAt, b.IsActive);
}
