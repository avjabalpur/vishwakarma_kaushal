using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Reviews;

/// <summary>
/// Admins hide abusive reviews (with a reason) and restore them. Ratings are recalculated in the same transaction;
/// every change is audited (entity_type "review").
/// </summary>
public sealed class ReviewModeration(IReviewRepository reviews, IAuditLog audit, IUnitOfWork unitOfWork, ICurrentUser currentUser, IClock clock)
{
    public async Task<Result> HideAsync(Guid reviewId, string? reason, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var clean = reason?.Trim();
        if (string.IsNullOrEmpty(clean) || clean.Length > ReviewRules.MaxHiddenReasonLength) return ReviewErrors.HideReasonRequired;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var review = await reviews.LockAsync(reviewId, ct).ConfigureAwait(false);
        if (review is null) return ReviewErrors.NotFound;
        if (review.Status == ReviewStatuses.Hidden) return ReviewErrors.AlreadyHidden;

        await reviews.HideAsync(reviewId, clean, adminId, clock.UtcNow, ct).ConfigureAwait(false);
        await reviews.RefreshRatingsAsync(review.ProviderId, review.CustomerId, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "review.hidden", "review", reviewId, new { Reason = clean }), ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> RestoreAsync(Guid reviewId, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var review = await reviews.LockAsync(reviewId, ct).ConfigureAwait(false);
        if (review is null) return ReviewErrors.NotFound;
        if (review.Status != ReviewStatuses.Hidden) return ReviewErrors.NotHidden;

        await reviews.RestoreAsync(reviewId, ct).ConfigureAwait(false);
        await reviews.RefreshRatingsAsync(review.ProviderId, review.CustomerId, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "review.restored", "review", reviewId, new { OldReason = review.HiddenReason }), ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }
}
