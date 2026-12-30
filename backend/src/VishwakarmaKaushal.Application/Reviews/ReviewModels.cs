using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Reviews;

/// <summary>Who wrote a review: the booking's customer (about the professional) or its professional (about the customer).</summary>
public static class ReviewAuthors
{
    public const string Customer = "customer";
    public const string Provider = "provider";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Customer, Provider };
}

public static class ReviewStatuses
{
    public const string Published = "published";
    public const string Hidden = "hidden";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.Ordinal) { Published, Hidden };
}

/// <summary>A rating from 1 (not happy) to 5 (very happy) with an optional comment.</summary>
public static class ReviewRules
{
    public const int MinRating = 1;
    public const int MaxRating = 5;
    public const int MaxCommentLength = 1000;
    public const int MaxHiddenReasonLength = 500;
}

/// <summary>Rating: 1 (not happy) to 5 (very happy). Comment: optional, up to 1000 characters.</summary>
public sealed record ReviewInput(int Rating, string? Comment);

/// <summary>A review on a booking, as one of its two sides sees it. Author: customer or provider. Status: published or hidden.</summary>
public sealed record BookingReview(Guid Id, string Author, int Rating, string? Comment, string Status, DateTimeOffset CreatedAt);

/// <summary>
/// Reviews on one booking for the person viewing it. Mine: what they wrote (also when hidden). Theirs: what the other
/// side wrote about them (published only). CanReview: the booking is completed, they have not reviewed yet and the
/// window (until OpenUntil) is still open. CounterpartRating: the other side's average from published reviews.
/// </summary>
public sealed record BookingReviewState(
    BookingReview? Mine,
    BookingReview? Theirs,
    bool CanReview,
    DateTimeOffset? OpenUntil,
    decimal CounterpartRatingAvg,
    int CounterpartRatingCount);

/// <summary>
/// A customer's published review of a professional, for anyone to read. ReviewerName: the customer's first name only
/// (null when they have not given a name).
/// </summary>
public sealed record ProviderReview(
    Guid Id,
    int Rating,
    string? Comment,
    string? ReviewerName,
    string ServiceNameEn,
    string ServiceNameHi,
    DateTimeOffset CreatedAt);

/// <summary>A review in the admin list (both directions, published and hidden).</summary>
public sealed record AdminReview(
    Guid Id,
    Guid BookingId,
    string BookingCode,
    string Author,
    int Rating,
    string? Comment,
    string Status,
    string? HiddenReason,
    DateTimeOffset? HiddenAt,
    string? HiddenByName,
    string? CustomerName,
    Guid ProviderId,
    string? ProviderName,
    string ServiceNameEn,
    string ServiceNameHi,
    DateTimeOffset CreatedAt);

/// <summary>The booking fields a new review needs.</summary>
public sealed record ReviewableBooking(
    Guid Id,
    string Code,
    string Status,
    Guid CustomerId,
    Guid ProviderId,
    Guid ProviderUserId,
    DateTimeOffset? CompletedAt);

public sealed record NewReview(
    Guid Id,
    Guid BookingId,
    Guid CustomerId,
    Guid ProviderId,
    string Author,
    int Rating,
    string? Comment,
    DateTimeOffset Now);

/// <summary>The review fields moderation needs.</summary>
public sealed record ModeratedReview(Guid Id, string Status, Guid CustomerId, Guid ProviderId, string? HiddenReason);

public static class ReviewErrors
{
    public static readonly Error NotFound = Error.NotFound("review.not_found", "Review not found.");

    public static readonly Error BookingNotFound = Error.NotFound("booking.not_found", "Booking not found.");

    public static readonly Error Invalid = Error.Validation(
        "review.invalid", "Choose a rating from 1 to 5; keep the comment under 1000 characters.");

    public static readonly Error NotCompleted = Error.Conflict(
        "review.not_completed", "You can rate this booking once the work is completed.");

    public static readonly Error WindowClosed = Error.Conflict(
        "review.window_closed", "The time to rate this booking has passed.");

    public static readonly Error AlreadyReviewed = Error.Conflict(
        "review.already_reviewed", "You have already rated this booking.");

    public static readonly Error HideReasonRequired = Error.Validation(
        "review.hide_reason_required", "Give the reason for hiding this review (up to 500 characters).");

    public static readonly Error AlreadyHidden = Error.Conflict("review.already_hidden", "This review is already hidden.");

    public static readonly Error NotHidden = Error.Conflict("review.not_hidden", "This review is not hidden.");
}

public interface IReviewRepository
{
    /// <summary>The booking with its two sides; null when it does not exist.</summary>
    Task<ReviewableBooking?> GetBookingAsync(Guid bookingId, CancellationToken ct);

    /// <summary>Adds the review; false when this side has already reviewed the booking.</summary>
    Task<bool> AddAsync(NewReview review, CancellationToken ct);

    /// <summary>
    /// Recalculates the professional's rating (customers' published reviews) and the customer's rating (professionals'
    /// published reviews).
    /// </summary>
    Task RefreshRatingsAsync(Guid providerId, Guid customerId, CancellationToken ct);

    /// <summary>Both reviews of a booking (published and hidden).</summary>
    Task<IReadOnlyList<BookingReview>> GetForBookingAsync(Guid bookingId, CancellationToken ct);

    Task<(decimal Avg, int Count)> GetProviderRatingAsync(Guid providerId, CancellationToken ct);

    Task<(decimal Avg, int Count)> GetCustomerRatingAsync(Guid customerId, CancellationToken ct);

    /// <summary>Customers' published reviews of an approved professional, newest first; null when there is no such professional.</summary>
    Task<PagedResult<ProviderReview>?> ListForProviderAsync(Guid providerId, SortRequest? sort, PageRequest page, CancellationToken ct);

    /// <summary>All reviews, newest first. Status and author filter when given.</summary>
    Task<PagedResult<AdminReview>> ListForAdminAsync(string? status, string? author, ListQuery list, PageRequest page, CancellationToken ct);

    /// <summary>The review locked for update; null when it does not exist.</summary>
    Task<ModeratedReview?> LockAsync(Guid reviewId, CancellationToken ct);

    Task HideAsync(Guid reviewId, string reason, Guid adminId, DateTimeOffset now, CancellationToken ct);

    Task RestoreAsync(Guid reviewId, CancellationToken ct);
}
