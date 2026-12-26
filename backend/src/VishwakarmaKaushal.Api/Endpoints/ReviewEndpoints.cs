using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Reviews;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>Rating: 1 (not happy) to 5 (very happy). Comment: optional, up to 1000 characters.</summary>
public sealed record ReviewRequest(int Rating, string? Comment);

/// <summary>Reason: why the review is hidden (up to 500 characters). Kept for admins only.</summary>
public sealed record HideReviewRequest(string? Reason);

/// <summary>
/// Reviews: after a completed booking the customer and the professional rate each other once. Customers' reviews of a
/// professional are public; admins hide abusive reviews.
/// </summary>
internal static class ReviewEndpoints
{
    public static RouteGroupBuilder MapReviewEndpoints(this RouteGroupBuilder api)
    {
        api.MapPost("/bookings/{id:guid}/review", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, ReviewRequest b,
                BookingReviewing r, HttpContext http, CancellationToken ct) =>
                NoContentOr(await r.SubmitAsync(id, new ReviewInput(b.Rating, b.Comment), ct), http))
            .WithTags("Bookings")
            .RequirePermission(Permissions.ReviewCreate)
            .WithSummary("Customer or professional: rates the other side of a completed booking, once, within the review window "
                + "(admin setting booking.review_window_days). Published at once; the other side is told.");

        api.MapGet("/providers/{id:guid}/reviews", async Task<Results<Ok<PagedResult<ProviderReview>>, ProblemHttpResult>> (Guid id,
                string? sort, string? dir, int? page, int? pageSize, PaginationPolicy paging, ReviewQueries q, HttpContext http,
                CancellationToken ct) =>
                Respond(await q.ListForProviderAsync(id, ListSorts.PublicReviews.Query(null, sort, dir).Sort, paging.Request(page, pageSize), ct), http))
            .WithTags("Providers")
            .AllowAnonymous()
            .WithSummary("What customers said about an approved professional: published reviews, newest first, a page at a time. "
                + "Only the customer's first name is shown. sort: createdAt or rating, dir: asc or desc.");

        var admin = api.MapGroup("/admin/reviews").WithTags("Admin").RequirePermission(Permissions.ReviewModerate);

        admin.MapGet("", (string? status, string? author, string? search, string? sort, string? dir, int? page, int? pageSize,
                PaginationPolicy paging, ReviewQueries q, CancellationToken ct) =>
                q.ListForAdminAsync(status, author, ListSorts.Reviews.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .WithSummary("All reviews, newest first, a page at a time. status: published or hidden; author: customer or provider. "
                + "search: the comment, booking code, or a customer or professional name; sort: createdAt or rating; dir: asc or desc.");

        admin.MapPost("/{id:guid}/hide", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, HideReviewRequest b,
                ReviewModeration m, HttpContext http, CancellationToken ct) => NoContentOr(await m.HideAsync(id, b.Reason, ct), http))
            .WithSummary("Hides an abusive review (reason required). Ratings are recalculated. Audited.");

        admin.MapPost("/{id:guid}/restore", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, ReviewModeration m,
                HttpContext http, CancellationToken ct) => NoContentOr(await m.RestoreAsync(id, ct), http))
            .WithSummary("Publishes a hidden review again. Ratings are recalculated. Audited.");

        return api;
    }
}
