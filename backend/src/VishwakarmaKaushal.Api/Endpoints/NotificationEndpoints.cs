using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Notifications;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>The signed-in user's in-app notifications (customers, providers and admins alike).</summary>
internal static class NotificationEndpoints
{
    public static RouteGroupBuilder MapNotificationEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/me/notifications").WithTags("Notifications").RequireAuthorization();

        group.MapGet("/", (bool? unreadOnly, int? page, int? pageSize, PaginationPolicy paging, NotificationFeed feed, CancellationToken ct) =>
                feed.ListAsync(unreadOnly == true, paging.Request(page, pageSize), ct))
            .WithSummary("Newest first, with the number of unread notifications.");

        group.MapPost("/{id:guid}/read", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, NotificationFeed feed, HttpContext http, CancellationToken ct) =>
            NoContentOr(await feed.MarkReadAsync(id, ct), http));

        group.MapPost("/read-all", async (NotificationFeed feed, CancellationToken ct) =>
        {
            await feed.MarkAllReadAsync(ct);
            return TypedResults.NoContent();
        });

        return api;
    }
}
