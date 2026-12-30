using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Feedback;

/// <summary>
/// Admins read feedback about the platform, set its status and answer it. The sender is told when there is a new
/// answer or the status changes. Every change is audited (entity_type "app_feedback").
/// </summary>
public sealed class FeedbackManagement(
    IFeedbackRepository feedback,
    INotificationWriter notifications,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    /// <summary>Admin list. Status and kind filter when valid; anything else means all.</summary>
    public Task<PagedResult<AdminFeedback>> ListAsync(string? status, string? kind, ListQuery list, PageRequest page, CancellationToken ct) =>
        feedback.ListForAdminAsync(
            status is not null && FeedbackStatuses.All.Contains(status) ? status : null,
            kind is not null && FeedbackKinds.All.Contains(kind) ? kind : null,
            list,
            page,
            ct);

    public async Task<Result> RespondAsync(Guid id, FeedbackResponseInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var adminId = currentUser.RequireUserId();
        var reply = string.IsNullOrWhiteSpace(input.Reply) ? null : input.Reply.Trim();
        if (input.Status is null || !FeedbackStatuses.All.Contains(input.Status) || reply is { Length: > FeedbackRules.MaxReplyLength })
        {
            return FeedbackErrors.InvalidResponse;
        }

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var current = await feedback.LockAsync(id, ct).ConfigureAwait(false);
        if (current is null) return FeedbackErrors.NotFound;

        var newReply = reply is not null && reply != current.AdminReply ? reply : null;
        var statusChanged = input.Status != current.Status;
        if (newReply is null && !statusChanged) return FeedbackErrors.NoChange;

        var now = clock.UtcNow;
        await feedback.UpdateAsync(new FeedbackUpdate(id, input.Status, newReply, adminId, now), ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "feedback.updated", "app_feedback", id, new
        {
            OldStatus = current.Status,
            Status = input.Status,
            Replied = newReply is not null,
        }), ct).ConfigureAwait(false);

        var type = newReply is not null ? "feedback.replied" : "feedback.status_changed";
        await notifications.AddAsync(current.UserId, type, new { feedbackId = id, status = input.Status, source = current.Source }, ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }
}
