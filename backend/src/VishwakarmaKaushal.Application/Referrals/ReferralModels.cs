using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Referrals;

/// <summary>Who is on each side of a referral, decided when it qualifies.</summary>
public static class ReferralParties
{
    public const string Customer = "customer";
    public const string Provider = "provider";

    public static readonly IReadOnlyList<string> All = [Customer, Provider];
}

public static class RewardKinds
{
    public const string None = "none";
    public const string BookingCredit = "booking_credit";
    public const string Cash = "cash";
    public const string FeeWaiver = "fee_waiver";

    /// <summary>Customers get credit, never cash. Professionals get cash; a new professional may get the joining fee waived.</summary>
    public static IReadOnlyList<string> AllowedFor(string party, bool isReferred) => party switch
    {
        ReferralParties.Customer => [None, BookingCredit],
        ReferralParties.Provider when isReferred => [None, Cash, FeeWaiver],
        ReferralParties.Provider => [None, Cash],
        _ => [],
    };

    /// <summary>Kinds that carry an amount (a fee waiver is always the current joining fee).</summary>
    public static bool HasAmount(string kind) => kind is BookingCredit or Cash;
}

public static class ReferralStatuses
{
    public const string Pending = "pending";
    public const string Qualified = "qualified";
    public const string Cancelled = "cancelled";
}

public static class RewardStatuses
{
    public const string Earned = "earned";
    public const string Paid = "paid";
    public const string Used = "used";
    public const string Cancelled = "cancelled";
}

/// <summary>The reward rule for one pair: who invites (referrer) and who joins (referred).</summary>
public sealed record ReferralRule(
    string ReferrerType,
    string ReferredType,
    bool IsActive,
    string ReferrerReward,
    long ReferrerAmountPaise,
    string ReferredReward,
    long ReferredAmountPaise,
    int? MonthlyCap,
    DateTimeOffset UpdatedAt,
    string? UpdatedByName);

public sealed record ReferralRuleInput(
    bool? IsActive,
    string? ReferrerReward,
    long? ReferrerAmountPaise,
    string? ReferredReward,
    long? ReferredAmountPaise,
    int? MonthlyCap);

/// <summary>What a signed-in user sees: their code, how many people joined with it, and what they can earn now.</summary>
public sealed record MyReferral(
    string Code,
    string Party,
    int Invited,
    int Qualified,
    long CreditEarnedPaise,
    long CreditAvailablePaise,
    long CashEarnedPaise,
    IReadOnlyList<ReferralOffer> Offers);

/// <summary>An active rule for the user's side: inviting a {ReferredType} earns ReferrerReward; the friend gets ReferredReward.</summary>
public sealed record ReferralOffer(string ReferredType, string ReferrerReward, long ReferrerAmountPaise, string ReferredReward, long ReferredAmountPaise);

public sealed record AdminReferralReward(Guid Id, string Side, string Kind, long AmountPaise, string Status, DateTimeOffset? SettledAt, string? Note);

public sealed record AdminReferral(
    Guid Id,
    Guid ReferrerId,
    string ReferrerName,
    string ReferrerPhone,
    Guid ReferredId,
    string ReferredName,
    string ReferredPhone,
    string Status,
    string? ReferrerType,
    string? ReferredType,
    DateTimeOffset CreatedAt,
    DateTimeOffset? QualifiedAt,
    string? CancelReason,
    IReadOnlyList<AdminReferralReward> Rewards);

/// <summary>Counts for the admin page header.</summary>
public sealed record ReferralSummary(long Pending, long Qualified, long CashToPayPaise, long CashToPayCount, long CreditOutstandingPaise);

public static class ReferralErrors
{
    public static readonly Error UnknownRule = Error.NotFound("referrals.unknown_rule", "Choose customer or provider on both sides.");

    public static readonly Error InvalidRule = Error.Validation(
        "referrals.invalid_rule",
        "Choose a reward each side is allowed to get, an amount above 0 for credit or cash, and a monthly limit of 1 to 1000.");

    public static readonly Error NotFound = Error.NotFound("referrals.not_found", "Referral not found.");

    public static readonly Error NotPending = Error.Conflict("referrals.not_pending", "Only a pending referral can be cancelled; cancel its rewards instead.");

    public static readonly Error RewardNotFound = Error.NotFound("referrals.reward_not_found", "Reward not found.");

    public static readonly Error RewardSettled = Error.Conflict("referrals.reward_settled", "This reward is already paid, used or cancelled.");

    public static readonly Error InvalidSettlement = Error.Validation(
        "referrals.invalid_settlement",
        "Mark only cash rewards as paid, and give a reason (5 to 500 characters) when cancelling.");
}

/// <summary>Data access for referral codes, referrals, rules and rewards (Dapper in Infrastructure).</summary>
public interface IReferralRepository
{
    Task<string?> GetCodeAsync(Guid userId, CancellationToken ct);

    /// <summary>Saves the code unless the user already has one or the code is taken; false when nothing was saved.</summary>
    Task<bool> TryCreateCodeAsync(Guid userId, string code, CancellationToken ct);

    /// <summary>The owner of an active account with this code.</summary>
    Task<Guid?> FindActiveReferrerAsync(string code, CancellationToken ct);

    Task CreateReferralAsync(Guid referrerId, Guid referredId, DateTimeOffset now, CancellationToken ct);

    /// <summary>"provider" when the user has an approved professional profile, else "customer".</summary>
    Task<string> GetPartyAsync(Guid userId, CancellationToken ct);

    Task<(Guid Id, Guid ReferrerId)?> GetPendingReferralOfAsync(Guid referredId, CancellationToken ct);

    Task MarkQualifiedAsync(Guid referralId, string referrerType, string referredType, DateTimeOffset now, CancellationToken ct);

    /// <summary>Rewards the referrer earned under this pair this calendar month (India time), cancelled ones excluded.</summary>
    Task<int> CountReferrerRewardsThisMonthAsync(Guid referrerId, string referrerType, string referredType, DateTimeOffset now, CancellationToken ct);

    Task AddRewardAsync(Guid referralId, Guid userId, string side, string kind, long amountPaise, string status, string? note, CancellationToken ct);

    /// <summary>Writes a 'waived' joining-fee record for the professional of this user, unless one exists.</summary>
    Task WaiveJoiningFeeAsync(Guid userId, Guid adminId, string note, DateTimeOffset now, CancellationToken ct);

    Task<ReferralRule?> GetRuleAsync(string referrerType, string referredType, CancellationToken ct);

    Task<IReadOnlyList<ReferralRule>> GetRulesAsync(CancellationToken ct);

    Task UpdateRuleAsync(string referrerType, string referredType, ReferralRuleInput input, Guid adminId, CancellationToken ct);

    Task<(int Invited, int Qualified, long CreditPaise, long CreditAvailablePaise, long CashPaise)> GetStatsAsync(Guid userId, CancellationToken ct);

    /// <summary>The user's earned booking credit with something left, oldest first, locked for this transaction.</summary>
    Task<IReadOnlyList<(Guid Id, long RemainingPaise)>> LockAvailableCreditAsync(Guid userId, CancellationToken ct);

    /// <summary>Uses part of a credit on a booking; the reward becomes 'used' when nothing is left.</summary>
    Task UseCreditAsync(Guid rewardId, Guid bookingId, long amountPaise, DateTimeOffset now, CancellationToken ct);

    Task<PagedResult<AdminReferral>> GetReferralsAsync(string? status, ListQuery list, PageRequest page, CancellationToken ct);

    Task<ReferralSummary> GetSummaryAsync(CancellationToken ct);

    Task<(string Status, Guid ReferredId)?> GetReferralStatusAsync(Guid id, CancellationToken ct);

    Task CancelReferralAsync(Guid id, Guid adminId, string reason, DateTimeOffset now, CancellationToken ct);

    Task<(string Kind, string Status, Guid UserId, long AmountPaise)?> GetRewardAsync(Guid id, CancellationToken ct);

    Task SettleRewardAsync(Guid id, string status, Guid adminId, string? note, DateTimeOffset now, CancellationToken ct);
}
