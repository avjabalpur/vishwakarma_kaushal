using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Verification;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>Decision is "approve", "reject" or "request_changes". A reason is required unless approving.</summary>
public sealed record VerificationDecisionRequest(string? Decision, string? Reason = null);

/// <summary>Admin review of provider applications. Decisions and document views are audited.</summary>
internal static class VerificationEndpoints
{
    public static RouteGroupBuilder MapVerificationEndpoints(this RouteGroupBuilder api)
    {
        var group = api.MapGroup("/admin/verification").WithTags("Admin: verification");

        group.MapGet("/applications", (string? status, string? search, string? sort, string? dir, int? page, int? pageSize, PaginationPolicy paging,
                VerificationReview r, CancellationToken ct) =>
                r.GetQueueAsync(status, ListSorts.Applications.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .RequirePermission(Permissions.VerificationReview)
            .WithSummary("Applications waiting for a decision (oldest first), or all with the given status. search: name or phone; "
                + "sort: submittedAt, createdAt or name; dir: asc or desc.");

        group.MapGet("/applications/{id:guid}", async Task<Results<Ok<ApplicationDetail>, ProblemHttpResult>> (Guid id, VerificationReview r, HttpContext http, CancellationToken ct) =>
                Respond(await r.GetDetailAsync(id, ct), http))
            .RequirePermission(Permissions.VerificationReview);

        group.MapPost("/applications/{id:guid}/start-review", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, VerificationReview r, HttpContext http, CancellationToken ct) =>
                NoContentOr(await r.StartReviewAsync(id, ct), http))
            .RequirePermission(Permissions.VerificationReview);

        group.MapPost("/applications/{id:guid}/decision", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, VerificationDecisionRequest b, VerificationReview r, HttpContext http, CancellationToken ct) =>
                NoContentOr(await r.DecideAsync(id, b.Decision, b.Reason, ct), http))
            .RequirePermission(Permissions.VerificationReview);

        group.MapGet("/documents/{id:guid}", OpenDocumentAsync)
            .RequirePermission(Permissions.VerificationDocumentsView)
            .WithSummary("Streams a verification document (never a public URL). Each view is written to the audit log.");

        return api;
    }

    private static async Task<Results<FileStreamHttpResult, ProblemHttpResult>> OpenDocumentAsync(
        Guid id, VerificationReview r, HttpContext http, CancellationToken ct)
    {
        var result = await r.OpenDocumentAsync(id, ct);
        if (result.IsFailure) return result.Error!.ToProblem(http);
        http.Response.Headers.CacheControl = "private, no-store";
        http.Response.Headers.XContentTypeOptions = "nosniff";
        return TypedResults.File(result.Value.Content, result.Value.ContentType);
    }
}
