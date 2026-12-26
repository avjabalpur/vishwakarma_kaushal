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

    /// <summary>Writes an admin's entry and updates the balance, in the caller's transaction.</summary>
    Task<Guid> AddEntryAsync(LedgerEntryInput entry, CancellationToken ct);

    /// <summary>An entry of the professional, with whether it was already reversed.</summary>
    Task<(string Kind, long AmountPaise, bool Reversed)?> GetEntryAsync(Guid providerId, Guid entryId, CancellationToken ct);

    Task<PagedResult<CommissionBalanceItem>> ListBalancesAsync(string? filter, DateOnly today, ListQuery list, PageRequest page,
        CancellationToken ct);

    Task<CommissionTotals> GetTotalsAsync(DateOnly today, CancellationToken ct);

    Task<IReadOnlyList<CommissionMonth>> GetMonthsAsync(DateTimeOffset from, CancellationToken ct);

    /// <summary>The professional's display name, business name and phone, for the admin page.</summary>
    Task<(string? Name, string? BusinessName, string Phone)?> GetProviderNameAsync(Guid providerId, CancellationToken ct);
}

/// <summary>An entry an admin adds: amount signed as stored (positive: the professional owes more).</summary>
public sealed record LedgerEntryInput(
    Guid ProviderId,
    string Kind,
    long AmountPaise,
    string? Method,
    string? Reference,
    DateOnly? PaidOn,
    string? Reason,
    Guid? ReversesId,
    Guid RecordedBy,
    DateTimeOffset Now);

/// <summary>A professional on the admin commission list.</summary>
public sealed record CommissionBalanceItem(
    Guid ProviderId,
    string? Name,
    string? BusinessName,
    string Phone,
    string AccountType,
    long BalancePaise,
    long OverduePaise,
    DateTimeOffset? BlockedAt);

/// <summary>Platform-wide: owed by professionals, owed to professionals, overdue and how many are blocked.</summary>
public sealed record CommissionTotals(long OwedPaise, long CreditPaise, long OverduePaise, int BlockedCount);

/// <summary>One month (India time): bookings charged, their work value, commission, credits, payments and payouts.</summary>
public sealed record CommissionMonth(
    string Month,
    int Bookings,
    long WorkPaise,
    long CommissionPaise,
    long CreditsPaise,
    long CollectedPaise,
    long PaidOutPaise,
    long WaivedPaise);

/// <summary>A professional's commission for admins.</summary>
public sealed record AdminProviderCommission(
    Guid ProviderId,
    string? Name,
    string? BusinessName,
    string Phone,
    string AccountType,
    long BalancePaise,
    long OverduePaise,
    DateOnly? NextDueOn,
    long NextDuePaise,
    DateTimeOffset? BlockedAt,
    CommissionRule Rule);

/// <summary>Money received from or paid to a professional.</summary>
public sealed record LedgerMoneyInput(long AmountPaise, string? Method, string? Reference, DateOnly? PaidOn, string? Note);

/// <summary>A correction: waiver (reduces what is owed), adjustment (signed) or reversal of an earlier entry.</summary>
public sealed record LedgerCorrectionInput(string? Kind, long AmountPaise, string? Reason, Guid? ReversesId);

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
    DateTimeOffset CreatedAt,
    bool Reversed);

/// <summary>What the platform charged and credited on one completed booking (for the professional and admins).</summary>
public sealed record BookingPlatformFee(
    long BasePaise,
    int RateBps,
    long AmountPaise,
    DateOnly? DueOn,
    long OfferCreditPaise,
    long ReferralCreditPaise,
    bool Reversed = false);

/// <summary>The rule in force, for the professional's page and the booking request screen.</summary>
public sealed record CommissionRule(int RateBps, long MinPaise, long MaxPaise, int DueDays, int WarningDays);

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
    public static readonly Domain.Common.Error ProviderNotFound = Domain.Common.Error.NotFound("commission.provider_not_found", "Professional not found.");
    public static readonly Domain.Common.Error EntryNotFound = Domain.Common.Error.NotFound("commission.entry_not_found", "Entry not found.");
    public static readonly Domain.Common.Error InvalidAmount = Domain.Common.Error.Validation("commission.invalid_amount",
        "Enter an amount above zero and up to ₹1,00,00,000.");
    public static readonly Domain.Common.Error InvalidMethod = Domain.Common.Error.Validation("commission.invalid_method",
        "Choose how the money was paid: cash, UPI, bank transfer or other.");
    public static readonly Domain.Common.Error InvalidDate = Domain.Common.Error.Validation("commission.invalid_date",
        "Enter the date the money was paid: today or up to a year ago.");
    public static readonly Domain.Common.Error InvalidText = Domain.Common.Error.Validation("commission.invalid_text",
        "The reference can be up to 100 characters and the note up to 500.");
    public static readonly Domain.Common.Error ReasonRequired = Domain.Common.Error.Validation("commission.reason_required",
        "Give a reason (5 to 500 characters).");
    public static readonly Domain.Common.Error InvalidKind = Domain.Common.Error.Validation("commission.invalid_kind",
        "Choose waiver, adjustment or reversal.");
    public static readonly Domain.Common.Error WaiverTooLarge = Domain.Common.Error.Conflict("commission.waiver_too_large",
        "A waiver can be at most what the professional owes. To take off more, use an adjustment.");
    public static readonly Domain.Common.Error PayoutTooLarge = Domain.Common.Error.Conflict("commission.payout_too_large",
        "A payout can be at most what the platform owes this professional.");
    public static readonly Domain.Common.Error CannotReverse = Domain.Common.Error.Conflict("commission.cannot_reverse",
        "This entry is already reversed, or is itself a reversal.");

    public static readonly Domain.Common.Error Blocked = Domain.Common.Error.Conflict("commission.blocked",
        "Your platform fee is overdue. Pay it to get new bookings again.");
}
