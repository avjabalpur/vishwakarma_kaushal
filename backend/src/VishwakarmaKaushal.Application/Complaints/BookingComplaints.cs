using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Complaints;

/// <summary>
/// Customers report a problem with one of their bookings, and see the team's answer. Admins handle the queue: review,
/// resolve or reject with a note. The customer is notified; admin changes are audited (entity_type "complaint").
/// </summary>
public sealed class BookingComplaints(
    IComplaintRepository complaints,
    INotificationWriter notifications,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    /// <summary>Only the booking's customer, once the professional has accepted; one open complaint per booking.</summary>
    public async Task<Result> RaiseAsync(Guid bookingId, ComplaintInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var customerId = currentUser.RequireUserId();
        var description = input.Description?.Trim();
        if (input.Reason is null || !ComplaintReasons.All.Contains(input.Reason)
            || string.IsNullOrEmpty(description) || description.Length > ComplaintRules.MaxDescriptionLength)
        {
            return ComplaintErrors.Invalid;
        }

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var booking = await complaints.LockBookingAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is not { } b || b.CustomerId != customerId) return ComplaintErrors.BookingNotFound;
        if (!b.WasAccepted) return ComplaintErrors.NotYet;
        if (await complaints.HasOpenAsync(bookingId, ct).ConfigureAwait(false)) return ComplaintErrors.AlreadyOpen;

        await complaints.AddAsync(Guid.CreateVersion7(now), bookingId, customerId, input.Reason, description, now, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>The signed-in customer's complaints about this booking, newest first (empty when it is not theirs).</summary>
    public Task<IReadOnlyList<BookingComplaint>> ListMineAsync(Guid bookingId, CancellationToken ct) =>
        complaints.ListForBookingAsync(bookingId, currentUser.RequireUserId(), ct);

    /// <summary>Admin queue, newest first unless sorted. A status other than a known one means all.</summary>
    public Task<PagedResult<AdminComplaint>> ListAsync(string? status, ListQuery list, PageRequest page, CancellationToken ct) =>
        complaints.ListForAdminAsync(status is not null && ComplaintStatuses.All.Contains(status) ? status : null, list, page, ct);

    /// <summary>in_review (note optional), resolved or rejected (note required, shown to the customer).</summary>
    public async Task<Result> RespondAsync(Guid id, ComplaintResponseInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var adminId = currentUser.RequireUserId();
        var note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        var closing = input.Status is ComplaintStatuses.Resolved or ComplaintStatuses.Rejected;
        if (input.Status is not (ComplaintStatuses.InReview or ComplaintStatuses.Resolved or ComplaintStatuses.Rejected)
            || note is { Length: > ComplaintRules.MaxNoteLength } || (closing && note is null))
        {
            return ComplaintErrors.InvalidResponse;
        }

        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var complaint = await complaints.LockAsync(id, ct).ConfigureAwait(false);
        if (complaint is null) return ComplaintErrors.NotFound;
        if (ComplaintStatuses.IsClosed(complaint.Status)) return ComplaintErrors.Closed;

        await complaints.UpdateAsync(id, input.Status, note, adminId, now, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "complaint.updated", "complaint", id,
            new { oldStatus = complaint.Status, status = input.Status }), ct).ConfigureAwait(false);
        await notifications.AddAsync(complaint.RaisedBy, "complaint.updated",
            new { complaintId = id, bookingId = complaint.BookingId, code = complaint.BookingCode, status = input.Status }, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }
}
