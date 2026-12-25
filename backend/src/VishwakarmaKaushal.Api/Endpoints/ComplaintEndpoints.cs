using VishwakarmaKaushal.Application.Common;
using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Complaints;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>Reason: no_show, poor_quality, overcharging, behaviour, safety or other. Description: up to 2000 characters.</summary>
public sealed record RaiseComplaintRequest(string? Reason, string? Description);

/// <summary>Status: in_review, resolved or rejected. Note: shown to the customer; required to resolve or reject.</summary>
public sealed record RespondToComplaintRequest(string? Status, string? Note);

/// <summary>
/// Complaints about a booking: its customer reports a problem and sees the team's answer; admins handle the queue.
/// </summary>
internal static class ComplaintEndpoints
{
    public static RouteGroupBuilder MapComplaintEndpoints(this RouteGroupBuilder api)
    {
        var mine = api.MapGroup("/bookings/{bookingId:guid}/complaints").WithTags("Complaints").RequirePermission(Permissions.ComplaintCreate);

        mine.MapPost("", async Task<Results<NoContent, ProblemHttpResult>> (Guid bookingId, RaiseComplaintRequest b, BookingComplaints c,
                HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.RaiseAsync(bookingId, new ComplaintInput(b.Reason, b.Description), ct), http))
            .WithSummary("The booking's customer reports a problem, once the professional has accepted. One open complaint per booking.");

        mine.MapGet("", (Guid bookingId, BookingComplaints c, CancellationToken ct) => c.ListMineAsync(bookingId, ct))
            .WithSummary("The signed-in customer's complaints about this booking with the team's answer, newest first.");

        var admin = api.MapGroup("/admin/complaints").WithTags("Admin").RequirePermission(Permissions.ComplaintManage);

        admin.MapGet("", (string? status, string? search, string? sort, string? dir, int? page, int? pageSize, PaginationPolicy paging,
                BookingComplaints c, CancellationToken ct) =>
                c.ListAsync(status, ListSorts.Complaints.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .WithSummary("Complaints about bookings, newest first, a page at a time. status: open, in_review, resolved or rejected. "
                + "search: booking code, what happened, or a name or phone; sort: createdAt, resolvedAt or code; dir: asc or desc.");

        admin.MapPost("/{id:guid}/respond", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, RespondToComplaintRequest b,
                BookingComplaints c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.RespondAsync(id, new ComplaintResponseInput(b.Status, b.Note), ct), http))
            .WithSummary("Moves a complaint to in_review (assigned to you), or resolves or rejects it with a note. The customer is "
                + "notified. Audited.");

        return api;
    }
}
