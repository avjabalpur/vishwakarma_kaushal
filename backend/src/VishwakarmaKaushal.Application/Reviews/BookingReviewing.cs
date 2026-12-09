using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Domain.Bookings;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Reviews;

/// <summary>
/// Two-way reviews on a completed booking: the customer rates the professional and the professional rates the customer,
/// 1 (not happy) to 5 (very happy), once each, within the review window after completion. Reviews are published at once
/// and the other side is told.
/// </summary>
public sealed class BookingReviewing(
    IReviewRepository reviews,
    IAppSettings settings,
    INotificationWriter notifications,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    /// <summary>Rates the other side of a completed booking the signed-in user is part of.</summary>
    public async Task<Result> SubmitAsync(Guid bookingId, ReviewInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var userId = currentUser.RequireUserId();
        var comment = string.IsNullOrWhiteSpace(input.Comment) ? null : input.Comment.Trim();
        if (input.Rating is < ReviewRules.MinRating or > ReviewRules.MaxRating || comment is { Length: > ReviewRules.MaxCommentLength })
        {
            return ReviewErrors.Invalid;
        }

        var booking = await reviews.GetBookingAsync(bookingId, ct).ConfigureAwait(false);
        if (booking is null) return ReviewErrors.BookingNotFound;
        var author = booking.CustomerId == userId ? ReviewAuthors.Customer
            : booking.ProviderUserId == userId ? ReviewAuthors.Provider
            : null;
        if (author is null) return ReviewErrors.BookingNotFound;

        if (booking.Status != BookingStatus.Completed || booking.CompletedAt is null) return ReviewErrors.NotCompleted;
        var now = clock.UtcNow;
        if (now > await OpenUntilAsync(booking.CompletedAt.Value, ct).ConfigureAwait(false)) return ReviewErrors.WindowClosed;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var added = await reviews.AddAsync(
            new NewReview(Guid.CreateVersion7(now), bookingId, booking.CustomerId, booking.ProviderId, author, input.Rating, comment, now), ct)
            .ConfigureAwait(false);
        if (!added) return ReviewErrors.AlreadyReviewed;

        await reviews.RefreshRatingsAsync(booking.ProviderId, booking.CustomerId, ct).ConfigureAwait(false);
        var (recipient, type) = author == ReviewAuthors.Customer
            ? (booking.ProviderUserId, "booking.reviewed_by_customer")
            : (booking.CustomerId, "booking.reviewed_by_provider");
        await notifications.AddAsync(recipient, type, new { bookingId, code = booking.Code, rating = input.Rating }, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// The reviews on a booking for its customer or professional (<paramref name="viewer"/>), with whether they can
    /// still write theirs and the other side's rating.
    /// </summary>
    public async Task<BookingReviewState> GetStateAsync(Guid bookingId, string viewer, string status, DateTimeOffset? completedAt,
        Guid providerId, Guid customerId, CancellationToken ct)
    {
        var all = await reviews.GetForBookingAsync(bookingId, ct).ConfigureAwait(false);
        var mine = all.FirstOrDefault(r => r.Author == viewer);
        var theirs = all.FirstOrDefault(r => r.Author != viewer && r.Status == ReviewStatuses.Published);

        DateTimeOffset? openUntil = status == BookingStatus.Completed && completedAt is { } done
            ? await OpenUntilAsync(done, ct).ConfigureAwait(false)
            : null;
        var canReview = mine is null && openUntil is { } until && clock.UtcNow <= until;

        var (avg, count) = viewer == ReviewAuthors.Customer
            ? await reviews.GetProviderRatingAsync(providerId, ct).ConfigureAwait(false)
            : await reviews.GetCustomerRatingAsync(customerId, ct).ConfigureAwait(false);
        return new BookingReviewState(mine, theirs, canReview, openUntil, avg, count);
    }

    private async Task<DateTimeOffset> OpenUntilAsync(DateTimeOffset completedAt, CancellationToken ct)
    {
        var days = await settings.GetInt64Async(AppSettingKeys.BookingReviewWindowDays, ct).ConfigureAwait(false);
        return completedAt.AddDays(Math.Max(1, days));
    }
}
