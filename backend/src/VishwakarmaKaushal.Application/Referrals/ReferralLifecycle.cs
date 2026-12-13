using VishwakarmaKaushal.Application.Settings;

namespace VishwakarmaKaushal.Application.Referrals;

/// <summary>
/// The steps other flows call: record a referral at sign-up, check a fee waiver before approval, give rewards when a
/// referral qualifies, and use booking credit. All run inside the caller's transaction.
/// </summary>
public sealed class ReferralLifecycle(IReferralRepository referrals, IAppSettings settings)
{
    /// <summary>
    /// A new account that signed up with a code: remembered as pending. A wrong or own code is ignored, so sign-in
    /// never fails because of it.
    /// </summary>
    public async Task RecordSignupAsync(Guid newUserId, string? code, DateTimeOffset now, CancellationToken ct)
    {
        var normalized = Common.ShortCodes.Normalize(code);
        if (normalized is null) return;

        var referrerId = await referrals.FindActiveReferrerAsync(normalized, ct).ConfigureAwait(false);
        if (referrerId is not { } referrer || referrer == newUserId) return;

        await referrals.CreateReferralAsync(referrer, newUserId, now, ct).ConfigureAwait(false);
    }

    /// <summary>True when a pending referral's rule waives the joining fee for this user as a new professional.</summary>
    public async Task<bool> WaivesJoiningFeeAsync(Guid userId, CancellationToken ct)
    {
        var pending = await referrals.GetPendingReferralOfAsync(userId, ct).ConfigureAwait(false);
        if (pending is null) return false;

        var referrerType = await referrals.GetPartyAsync(pending.Value.ReferrerId, ct).ConfigureAwait(false);
        var rule = await referrals.GetRuleAsync(referrerType, ReferralParties.Provider, ct).ConfigureAwait(false);
        return rule is { IsActive: true, ReferredReward: RewardKinds.FeeWaiver };
    }

    /// <summary>
    /// The referred user qualified: as a professional when approved, as a customer after a first completed booking
    /// (called by the booking flow). Gives both sides the rewards of the active rule; the referrer's reward stops at the
    /// rule's monthly limit. Without a pending referral nothing happens.
    /// </summary>
    public async Task QualifyAsync(Guid referredUserId, string referredType, Guid actorId, DateTimeOffset now, CancellationToken ct)
    {
        var pending = await referrals.GetPendingReferralOfAsync(referredUserId, ct).ConfigureAwait(false);
        if (pending is not { } referral) return;

        var referrerType = await referrals.GetPartyAsync(referral.ReferrerId, ct).ConfigureAwait(false);
        await referrals.MarkQualifiedAsync(referral.Id, referrerType, referredType, now, ct).ConfigureAwait(false);

        var rule = await referrals.GetRuleAsync(referrerType, referredType, ct).ConfigureAwait(false);
        if (rule is not { IsActive: true }) return;

        if (rule.ReferrerReward != RewardKinds.None)
        {
            var earned = await referrals.CountReferrerRewardsThisMonthAsync(referral.ReferrerId, referrerType, referredType, now, ct)
                .ConfigureAwait(false);
            if (rule.MonthlyCap is null || earned < rule.MonthlyCap)
            {
                await referrals.AddRewardAsync(referral.Id, referral.ReferrerId, "referrer", rule.ReferrerReward, rule.ReferrerAmountPaise,
                    RewardStatuses.Earned, null, ct).ConfigureAwait(false);
            }
        }

        if (rule.ReferredReward == RewardKinds.FeeWaiver)
        {
            var fee = await settings.GetBooleanAsync(AppSettingKeys.ProviderJoiningFeeEnabled, ct).ConfigureAwait(false)
                ? await settings.GetInt64Async(AppSettingKeys.ProviderJoiningFeeAmountPaise, ct).ConfigureAwait(false)
                : 0;
            await referrals.WaiveJoiningFeeAsync(referredUserId, actorId, "Waived: joined with a referral code", now, ct).ConfigureAwait(false);
            await referrals.AddRewardAsync(referral.Id, referredUserId, "referred", RewardKinds.FeeWaiver, fee, RewardStatuses.Used, null, ct)
                .ConfigureAwait(false);
        }
        else if (rule.ReferredReward != RewardKinds.None)
        {
            await referrals.AddRewardAsync(referral.Id, referredUserId, "referred", rule.ReferredReward, rule.ReferredAmountPaise,
                RewardStatuses.Earned, null, ct).ConfigureAwait(false);
        }
    }

    /// <summary>
    /// Uses the customer's earned booking credit, oldest first, on a completed booking, up to what is left to pay.
    /// Returns the amount used (0 when there is no credit).
    /// </summary>
    public async Task<long> UseBookingCreditAsync(Guid customerId, Guid bookingId, long payablePaise, DateTimeOffset now, CancellationToken ct)
    {
        if (payablePaise <= 0) return 0;
        var credits = await referrals.LockAvailableCreditAsync(customerId, ct).ConfigureAwait(false);
        var used = 0L;
        foreach (var (rewardId, remaining) in credits)
        {
            var take = Math.Min(remaining, payablePaise - used);
            if (take <= 0) break;
            await referrals.UseCreditAsync(rewardId, bookingId, take, now, ct).ConfigureAwait(false);
            used += take;
        }

        return used;
    }
}
