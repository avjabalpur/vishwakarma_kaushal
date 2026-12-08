using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Referrals;

/// <summary>Admin changes: reward rules, cancelling a referral, settling a reward. All audited.</summary>
public sealed class ReferralCommands(
    IReferralRepository referrals,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    public async Task<Result> UpdateRuleAsync(string referrerType, string referredType, ReferralRuleInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var adminId = currentUser.RequireUserId();
        var existing = await referrals.GetRuleAsync(referrerType, referredType, ct).ConfigureAwait(false);
        if (existing is null) return ReferralErrors.UnknownRule;

        var referrerReward = input.ReferrerReward ?? RewardKinds.None;
        var referredReward = input.ReferredReward ?? RewardKinds.None;
        var clean = new ReferralRuleInput(
            input.IsActive ?? false,
            referrerReward,
            RewardKinds.HasAmount(referrerReward) ? input.ReferrerAmountPaise ?? 0 : 0,
            referredReward,
            RewardKinds.HasAmount(referredReward) ? input.ReferredAmountPaise ?? 0 : 0,
            input.MonthlyCap);

        var valid = RewardKinds.AllowedFor(referrerType, isReferred: false).Contains(referrerReward)
            && RewardKinds.AllowedFor(referredType, isReferred: true).Contains(referredReward)
            && AmountValid(referrerReward, clean.ReferrerAmountPaise!.Value)
            && AmountValid(referredReward, clean.ReferredAmountPaise!.Value)
            && clean.MonthlyCap is null or (>= 1 and <= 1000)
            && (clean.IsActive != true || referrerReward != RewardKinds.None || referredReward != RewardKinds.None);
        if (!valid) return ReferralErrors.InvalidRule;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await referrals.UpdateRuleAsync(referrerType, referredType, clean, adminId, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "referral_rule.updated", "referral_rule", Guid.Empty, new
        {
            referrerType,
            referredType,
            Old = new { existing.IsActive, existing.ReferrerReward, existing.ReferrerAmountPaise, existing.ReferredReward, existing.ReferredAmountPaise, existing.MonthlyCap },
            New = clean,
        }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Stops a pending referral (for example a fake account); it will never qualify.</summary>
    public async Task<Result> CancelReferralAsync(Guid id, string? reason, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var note = reason?.Trim();
        if (note is not { Length: >= 5 and <= 500 }) return ReferralErrors.InvalidSettlement;

        var found = await referrals.GetReferralStatusAsync(id, ct).ConfigureAwait(false);
        if (found is null) return ReferralErrors.NotFound;
        if (found.Value.Status != ReferralStatuses.Pending) return ReferralErrors.NotPending;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await referrals.CancelReferralAsync(id, adminId, note, clock.UtcNow, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "referral.cancelled", "referral", id, new { reason = note }), ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>"paid": a cash reward was paid by hand (note: how). "cancelled": the reward is withdrawn (note: why).</summary>
    public async Task<Result> SettleRewardAsync(Guid id, string? action, string? note, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var text = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        var reward = await referrals.GetRewardAsync(id, ct).ConfigureAwait(false);
        if (reward is null) return ReferralErrors.RewardNotFound;
        if (reward.Value.Status != RewardStatuses.Earned) return ReferralErrors.RewardSettled;

        var valid = action switch
        {
            RewardStatuses.Paid => reward.Value.Kind == RewardKinds.Cash && text is null or { Length: <= 500 },
            RewardStatuses.Cancelled => text is { Length: >= 5 and <= 500 },
            _ => false,
        };
        if (!valid) return ReferralErrors.InvalidSettlement;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await referrals.SettleRewardAsync(id, action!, adminId, text, clock.UtcNow, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", $"referral_reward.{action}", "referral_reward", id, new
        {
            reward.Value.Kind,
            reward.Value.AmountPaise,
            reward.Value.UserId,
            note = text,
        }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private static bool AmountValid(string kind, long amountPaise) =>
        RewardKinds.HasAmount(kind) ? amountPaise is >= 100 and <= 10_000_000 : amountPaise == 0;
}
