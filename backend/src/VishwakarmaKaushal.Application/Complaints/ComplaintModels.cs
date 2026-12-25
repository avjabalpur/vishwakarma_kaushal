using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Complaints;

public static class ComplaintReasons
{
    public static readonly IReadOnlySet<string> All =
        new HashSet<string> { "no_show", "poor_quality", "overcharging", "behaviour", "safety", "other" };
}

public static class ComplaintStatuses
{
    public const string Open = "open";
    public const string InReview = "in_review";
    public const string Resolved = "resolved";
    public const string Rejected = "rejected";

    public static readonly IReadOnlySet<string> All = new HashSet<string> { Open, InReview, Resolved, Rejected };

    public static bool IsClosed(string status) => status is Resolved or Rejected;
}

public static class ComplaintRules
{
    public const int MaxDescriptionLength = 2000;
    public const int MaxNoteLength = 1000;
}

/// <summary>A complaint about one booking as its customer sees it, with the team's note once closed.</summary>
public sealed record BookingComplaint(
    Guid Id,
    string Reason,
    string Description,
    string Status,
    string? ResolutionNote,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt);

/// <summary>A complaint in the admin queue, with the booking and both sides.</summary>
public sealed record AdminComplaint(
    Guid Id,
    Guid BookingId,
    string BookingCode,
    string BookingStatus,
    string ServiceNameEn,
    string ServiceNameHi,
    string Reason,
    string Description,
    string Status,
    string? CustomerName,
    string CustomerPhone,
    string? ProviderName,
    string ProviderPhone,
    string? AssignedToName,
    string? ResolutionNote,
    string? ResolvedByName,
    DateTimeOffset? ResolvedAt,
    DateTimeOffset CreatedAt);

public sealed record ComplaintInput(string? Reason, string? Description);

public sealed record ComplaintResponseInput(string? Status, string? Note);

/// <summary>A complaint's state read with a row lock.</summary>
public sealed record ComplaintState(Guid Id, Guid BookingId, string BookingCode, Guid RaisedBy, string Status);

public interface IComplaintRepository
{
    /// <summary>The booking's customer and whether the professional ever accepted it, read with a row lock.</summary>
    Task<(Guid CustomerId, bool WasAccepted, string Code)?> LockBookingAsync(Guid bookingId, CancellationToken ct);

    Task<bool> HasOpenAsync(Guid bookingId, CancellationToken ct);

    Task AddAsync(Guid id, Guid bookingId, Guid raisedBy, string reason, string description, DateTimeOffset now, CancellationToken ct);

    Task<IReadOnlyList<BookingComplaint>> ListForBookingAsync(Guid bookingId, Guid raisedBy, CancellationToken ct);

    Task<PagedResult<AdminComplaint>> ListForAdminAsync(string? status, ListQuery list, PageRequest page, CancellationToken ct);

    Task<ComplaintState?> LockAsync(Guid id, CancellationToken ct);

    /// <summary>in_review assigns it to the admin; resolved or rejected also records who closed it and when.</summary>
    Task UpdateAsync(Guid id, string status, string? note, Guid adminId, DateTimeOffset now, CancellationToken ct);
}

public static class ComplaintErrors
{
    public static readonly Error NotFound = Error.NotFound("complaint.not_found", "Complaint not found.");

    public static readonly Error BookingNotFound = Error.NotFound("booking.not_found", "Booking not found.");

    public static readonly Error Invalid = Error.Validation(
        "complaint.invalid", "Choose what went wrong and describe it in up to 2000 characters.");

    public static readonly Error NotYet = Error.Conflict(
        "complaint.not_yet", "You can report a problem once the professional has accepted the booking.");

    public static readonly Error AlreadyOpen = Error.Conflict(
        "complaint.already_open", "There is already an open complaint about this booking. Our team will get back to you.");

    public static readonly Error InvalidResponse = Error.Validation(
        "complaint.invalid_response", "Choose in review, resolved or rejected; a note of up to 1000 characters is needed to close it.");

    public static readonly Error Closed = Error.Conflict("complaint.closed", "This complaint is already closed.");
}
