using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Feedback;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>
/// Kind: feedback, suggestion or complaint. Message: up to 2000 characters. Source: website (default) or provider_panel.
/// </summary>
public sealed record SendFeedbackRequest(string? Kind, string? Message, string? Source);

/// <summary>Status: open, in_review, resolved or closed. Reply: optional answer the sender sees (up to 2000 characters).</summary>
public sealed record RespondToFeedbackRequest(string? Status, string? Reply);

/// <summary>
/// Feedback about the platform: signed-in customers and professionals send feedback, suggestions and complaints; admins
/// answer them and set their status.
/// </summary>
internal static class FeedbackEndpoints
{
    public static RouteGroupBuilder MapFeedbackEndpoints(this RouteGroupBuilder api)
    {
        var mine = api.MapGroup("/me/feedback").WithTags("Feedback").RequirePermission(Permissions.FeedbackCreate);

        mine.MapPost("", async Task<Results<NoContent, ProblemHttpResult>> (SendFeedbackRequest b, FeedbackSubmission s,
                HttpContext http, CancellationToken ct) => NoContentOr(await s.SubmitAsync(new FeedbackInput(b.Kind, b.Message, b.Source), ct), http))
            .WithSummary("Sends feedback, a suggestion or a complaint about the platform. "
                + "At most feedback.daily_limit (admin setting) per person in 24 hours.");

        mine.MapGet("", (string? search, string? sort, string? dir, int? page, int? pageSize, PaginationPolicy paging, FeedbackSubmission s,
                CancellationToken ct) => s.ListMineAsync(ListSorts.MyFeedback.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .WithSummary("The signed-in person's feedback with the admins' answers, newest first, a page at a time. "
                + "search: the message or the answer; sort: createdAt or repliedAt, dir: asc or desc.");

        var admin = api.MapGroup("/admin/feedback").WithTags("Admin").RequirePermission(Permissions.FeedbackManage);

        admin.MapGet("", (string? status, string? kind, string? search, string? sort, string? dir, int? page, int? pageSize,
                PaginationPolicy paging, FeedbackManagement m, CancellationToken ct) =>
                m.ListAsync(status, kind, ListSorts.Feedback.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .WithSummary("All feedback, newest first, a page at a time. status: open, in_review, resolved or closed; "
                + "kind: feedback, suggestion or complaint. search: the message, or the sender's name or phone; sort: createdAt or repliedAt; "
                + "dir: asc or desc.");

        admin.MapPost("/{id:guid}/respond", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, RespondToFeedbackRequest b,
                FeedbackManagement m, HttpContext http, CancellationToken ct) =>
                NoContentOr(await m.RespondAsync(id, new FeedbackResponseInput(b.Status, b.Reply), ct), http))
            .WithSummary("Sets the status and optionally answers. The sender is notified. Audited.");

        return api;
    }
}
