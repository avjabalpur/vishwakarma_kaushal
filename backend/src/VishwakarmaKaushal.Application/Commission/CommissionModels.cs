using VishwakarmaKaushal.Application.Common;

namespace VishwakarmaKaushal.Application.Commission;

/// <summary>
/// What completing a booking charges and credits: the commission (with the rule applied, kept on the booking) and the
/// platform-funded discounts credited to the professional.
/// </summary>
public sealed record CommissionCharge(
    Guid BookingId,
    Guid ProviderId,
    string AccountType,
    long BasePaise,
    int RateBps,
    long MinPaise,
    long MaxPaise,
    long AmountPaise,
    DateOnly DueOn,
    long OfferCreditPaise,
    long ReferralCreditPaise,
    DateTimeOffset Now);

/// <summary>A professional's ledger with the platform and their running balance (docs/architecture/commission.md).</summary>
public interface ICommissionRepository
{
    /// <summary>Writes the booking's commission and credits and updates the balance, in the caller's transaction.</summary>
    Task ChargeAsync(CommissionCharge charge, CancellationToken ct);

    /// <summary>The professional's standing, locking the provider row when <paramref name="forUpdate"/>.</summary>
    Task<CommissionStandingRow?> GetStandingAsync(Guid providerId, DateOnly today, bool forUpdate, CancellationToken ct);

    /// <summary>Professionals whose standing can change: something owed, or blocked.</summary>
    Task<IReadOnlyList<Guid>> ListToCheckAsync(CancellationToken ct);

    Task SetBlockedAsync(Guid providerId, DateTimeOffset? blockedAt, CancellationToken ct);

    Task SetWarnedAsync(Guid providerId, DateOnly dueOn, CancellationToken ct);

    Task<bool> IsBlockedAsync(Guid providerId, CancellationToken ct);

    Task<PagedResult<LedgerEntry>> ListEntriesAsync(Guid providerId, ListQuery list, PageRequest page, CancellationToken ct);

    Task<BookingPlatformFee?> GetBookingFeeAsync(Guid bookingId, CancellationToken ct);
}

/// <summary>
/// A professional's standing with the platform: the running balance, commission not yet due, the oldest unpaid due
/// date (payments pay the oldest first) and what must be paid by then, and the block and reminder already recorded.
/// </summary>
public sealed record CommissionStandingRow(
    Guid ProviderId,
    Guid UserId,
    string AccountType,
    long BalancePaise,
    long NotYetDuePaise,
    DateOnly? OldestDueOn,
    long DueByOldestPaise,
    DateTimeOffset? BlockedAt,
    DateOnly? WarnedDueOn);

/// <summary>One entry of a professional's ledger. RecordedByName is for admins only.</summary>
public sealed record LedgerEntry(
    Guid Id,
    string Kind,
    long AmountPaise,
    Guid? BookingId,
    string? BookingCode,
    DateOnly? DueOn,
    string? Method,
    string? Reference,
    DateOnly? PaidOn,
    string? Reason,
    string? RecordedByName,
    DateTimeOffset CreatedAt);

/// <summary>What the platform charged and credited on one completed booking (for the professional and admins).</summary>
public sealed record BookingPlatformFee(
    long BasePaise,
    int RateBps,
    long AmountPaise,
    DateOnly? DueOn,
    long OfferCreditPaise,
    long ReferralCreditPaise);

/// <summary>The rule in force, for the professional's page and the booking request screen.</summary>
public sealed record CommissionRule(int RateBps, long MinPaise, long MaxPaise, int DueDays);

/// <summary>The signed-in professional's commission page.</summary>
public sealed record ProviderCommissionSummary(
    long BalancePaise,
    long OverduePaise,
    DateOnly? NextDueOn,
    long NextDuePaise,
    bool Blocked,
    DateTimeOffset? BlockedAt,
    CommissionRule Rule,
    string PaymentInstructions);

public static class CommissionErrors
{
    public static readonly Domain.Common.Error Blocked = Domain.Common.Error.Conflict("commission.blocked",
        "Your platform fee is overdue. Pay it to get new bookings again.");
}
