using VishwakarmaKaushal.Application.Bookings;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;

using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Application.Commission;

/// <summary>The signed-in professional's platform fee: balance, what is due when, the rule and their entries.</summary>
public sealed class ProviderCommission(
    ICommissionRepository commission,
    IProviderRepository providers,
    IAppSettings settings,
    ICurrentUser currentUser,
    IClock clock)
{
    public async Task<Result<ProviderCommissionSummary>> GetSummaryAsync(CancellationToken ct)
    {
        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        var s = await commission.GetStandingAsync(providerId.Value, BookingTime.TodayInIndia(clock.UtcNow), forUpdate: false, ct)
            .ConfigureAwait(false);
        if (s is null) return ProviderErrors.NotStarted;

        var rule = await RuleAsync(s.AccountType, ct).ConfigureAwait(false);
        var instructions = await settings.GetTextAsync(AppSettingKeys.CommissionPaymentInstructions, ct).ConfigureAwait(false);
        return new ProviderCommissionSummary(s.BalancePaise, CommissionRules.Overdue(s.BalancePaise, s.NotYetDuePaise),
            s.BalancePaise > 0 ? s.OldestDueOn : null, s.BalancePaise > 0 ? s.DueByOldestPaise : 0, s.BlockedAt is not null, s.BlockedAt,
            rule, instructions);
    }

    public async Task<Result<PagedResult<LedgerEntry>>> ListEntriesAsync(ListQuery list, PageRequest page, CancellationToken ct)
    {
        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        var result = await commission.ListEntriesAsync(providerId.Value, list, page, ct).ConfigureAwait(false);
        // Which admin recorded an entry is for admins only.
        return result with { Items = result.Items.Select(e => e with { RecordedByName = null }).ToList() };
    }

    /// <summary>The rule for an account type, as admins set it.</summary>
    public async Task<CommissionRule> RuleAsync(string accountType, CancellationToken ct)
    {
        var rate = await settings.GetInt64Async(accountType == AccountTypes.Business
            ? AppSettingKeys.CommissionRateBusinessBps : AppSettingKeys.CommissionRateIndividualBps, ct).ConfigureAwait(false);
        return new CommissionRule((int)rate,
            await settings.GetInt64Async(AppSettingKeys.CommissionMinPaise, ct).ConfigureAwait(false),
            await settings.GetInt64Async(AppSettingKeys.CommissionMaxPaise, ct).ConfigureAwait(false),
            (int)await settings.GetInt64Async(AppSettingKeys.CommissionDueDays, ct).ConfigureAwait(false),
            (int)await settings.GetInt64Async(AppSettingKeys.CommissionWarningDays, ct).ConfigureAwait(false));
    }
}
