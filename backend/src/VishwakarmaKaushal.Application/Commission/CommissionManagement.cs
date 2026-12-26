using VishwakarmaKaushal.Application.Bookings;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Application.Commission;

/// <summary>
/// Admins and the platform's commission: who owes what, one professional's ledger, recording money received from or
/// paid to a professional, and corrections (waiver, adjustment, reversal). Every entry is audited and the professional
/// is told; their block is checked again at once, so paying unblocks them without waiting for the hourly check.
/// </summary>
public sealed class CommissionManagement(
    ICommissionRepository commission,
    ProviderCommission providerCommission,
    CommissionStanding standing,
    INotificationWriter notifications,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    /// <summary>Largest amount for one entry: ₹1,00,00,000.</summary>
    public const long MaxAmountPaise = 1_00_00_000L * 100;

    /// <summary>Filters of the balance list.</summary>
    public static readonly IReadOnlySet<string> Filters = new HashSet<string> { "owed", "overdue", "blocked", "credit" };

    public Task<PagedResult<CommissionBalanceItem>> ListBalancesAsync(string? filter, ListQuery list, PageRequest page, CancellationToken ct) =>
        commission.ListBalancesAsync(filter is not null && Filters.Contains(filter) ? filter : null, Today(), list, page, ct);

    public Task<CommissionTotals> GetTotalsAsync(CancellationToken ct) => commission.GetTotalsAsync(Today(), ct);

    /// <summary>The last <paramref name="months"/> months (1–24, India time), newest first.</summary>
    public Task<IReadOnlyList<CommissionMonth>> GetMonthsAsync(int? months, CancellationToken ct)
    {
        var count = Math.Clamp(months ?? 6, 1, 24);
        var today = Today();
        var first = new DateOnly(today.Year, today.Month, 1).AddMonths(1 - count);
        // Midnight in India, as UTC (the database takes UTC only).
        var from = new DateTimeOffset(first.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(5.5)).ToUniversalTime();
        return commission.GetMonthsAsync(from, ct);
    }

    public async Task<Result<AdminProviderCommission>> GetAsync(Guid providerId, CancellationToken ct)
    {
        var s = await commission.GetStandingAsync(providerId, Today(), forUpdate: false, ct).ConfigureAwait(false);
        var name = await commission.GetProviderNameAsync(providerId, ct).ConfigureAwait(false);
        if (s is null || name is not { } n) return CommissionErrors.ProviderNotFound;

        var rule = await providerCommission.RuleAsync(s.AccountType, ct).ConfigureAwait(false);
        return new AdminProviderCommission(providerId, n.Name, n.BusinessName, n.Phone, s.AccountType, s.BalancePaise,
            CommissionRules.Overdue(s.BalancePaise, s.NotYetDuePaise), s.BalancePaise > 0 ? s.OldestDueOn : null,
            s.BalancePaise > 0 ? s.DueByOldestPaise : 0, s.BlockedAt, rule);
    }

    public async Task<Result<PagedResult<LedgerEntry>>> ListEntriesAsync(Guid providerId, ListQuery list, PageRequest page, CancellationToken ct)
    {
        if (await commission.GetProviderNameAsync(providerId, ct).ConfigureAwait(false) is null) return CommissionErrors.ProviderNotFound;
        return await commission.ListEntriesAsync(providerId, list, page, ct).ConfigureAwait(false);
    }

    /// <summary>Money the professional paid the platform: reduces what they owe.</summary>
    public Task<Result> RecordPaymentAsync(Guid providerId, LedgerMoneyInput input, CancellationToken ct) =>
        RecordMoneyAsync(providerId, input, LedgerKinds.Payment, -1, ct);

    /// <summary>Money the platform paid the professional: at most what it owes them (e.g. offer credits).</summary>
    public Task<Result> RecordPayoutAsync(Guid providerId, LedgerMoneyInput input, CancellationToken ct) =>
        RecordMoneyAsync(providerId, input, LedgerKinds.Payout, 1, ct);

    /// <summary>
    /// A correction with a reason: a waiver forgives an amount, an adjustment adds (positive) or removes (negative) an
    /// amount, a reversal cancels an earlier entry (e.g. a completed booking refunded after a complaint).
    /// </summary>
    public async Task<Result> CorrectAsync(Guid providerId, LedgerCorrectionInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var reason = input.Reason?.Trim();
        if (reason is not { Length: >= 5 and <= 500 }) return CommissionErrors.ReasonRequired;
        if (input.Kind is not (LedgerKinds.Waiver or LedgerKinds.Adjustment or LedgerKinds.Reversal)) return CommissionErrors.InvalidKind;
        if (input.Kind != LedgerKinds.Reversal && (input.AmountPaise == 0 || Math.Abs(input.AmountPaise) > MaxAmountPaise
            || (input.Kind == LedgerKinds.Waiver && input.AmountPaise < 0)))
        {
            return CommissionErrors.InvalidAmount;
        }

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        if (await commission.GetStandingAsync(providerId, Today(), forUpdate: true, ct).ConfigureAwait(false) is not { } s)
        {
            return CommissionErrors.ProviderNotFound;
        }

        // A waiver forgives what is owed, never more (taking off more is an adjustment, made on purpose).
        if (input.Kind == LedgerKinds.Waiver && input.AmountPaise > s.BalancePaise) return CommissionErrors.WaiverTooLarge;

        long amount;
        Guid? reverses = null;
        if (input.Kind == LedgerKinds.Reversal)
        {
            if (input.ReversesId is not { } targetId) return CommissionErrors.EntryNotFound;
            var target = await commission.GetEntryAsync(providerId, targetId, ct).ConfigureAwait(false);
            if (target is null) return CommissionErrors.EntryNotFound;
            if (target.Value.Kind == LedgerKinds.Reversal || target.Value.Reversed) return CommissionErrors.CannotReverse;
            amount = -target.Value.AmountPaise;
            reverses = targetId;
        }
        else
        {
            amount = input.Kind == LedgerKinds.Waiver ? -input.AmountPaise : input.AmountPaise;
        }

        await AddAsync(s.UserId, new LedgerEntryInput(providerId, input.Kind, amount, null, null, null, reason, reverses,
            currentUser.RequireUserId(), clock.UtcNow), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private async Task<Result> RecordMoneyAsync(Guid providerId, LedgerMoneyInput input, string kind, int sign, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        if (input.AmountPaise <= 0 || input.AmountPaise > MaxAmountPaise) return CommissionErrors.InvalidAmount;
        if (input.Method is null || !LedgerMethods.All.Contains(input.Method)) return CommissionErrors.InvalidMethod;
        var today = Today();
        var paidOn = input.PaidOn ?? today;
        if (paidOn > today || paidOn < today.AddYears(-1)) return CommissionErrors.InvalidDate;
        var reference = input.Reference?.Trim();
        var note = input.Note?.Trim();
        if (reference?.Length > 100 || note?.Length > 500) return CommissionErrors.InvalidText;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        if (await commission.GetStandingAsync(providerId, today, forUpdate: true, ct).ConfigureAwait(false) is not { } s)
        {
            return CommissionErrors.ProviderNotFound;
        }

        // The platform pays out only what it owes (a negative balance).
        if (kind == LedgerKinds.Payout && input.AmountPaise > -s.BalancePaise) return CommissionErrors.PayoutTooLarge;

        await AddAsync(s.UserId, new LedgerEntryInput(providerId, kind, sign * input.AmountPaise, input.Method,
            string.IsNullOrEmpty(reference) ? null : reference, paidOn, string.IsNullOrEmpty(note) ? null : note, null,
            currentUser.RequireUserId(), clock.UtcNow), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private async Task AddAsync(Guid providerUserId, LedgerEntryInput entry, CancellationToken ct)
    {
        var id = await commission.AddEntryAsync(entry, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(entry.RecordedBy, "admin", "provider.ledger_entry_added", "provider", entry.ProviderId,
            new { entryId = id, entry.Kind, entry.AmountPaise, entry.Method, entry.Reference, entry.Reason, entry.ReversesId }), ct)
            .ConfigureAwait(false);
        await notifications.AddAsync(providerUserId, "commission.entry_added", new { kind = entry.Kind, amountPaise = entry.AmountPaise }, ct)
            .ConfigureAwait(false);
        await standing.ApplyAsync(entry.ProviderId, ct).ConfigureAwait(false);
    }

    private DateOnly Today() => BookingTime.TodayInIndia(clock.UtcNow);
}
