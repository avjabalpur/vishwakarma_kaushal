using VishwakarmaKaushal.Application.Bookings;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Application.Commission;

/// <summary>
/// Keeps a professional's standing in step with their balance: blocked from new bookings once an amount is overdue,
/// unblocked as soon as it is paid, and one reminder before the oldest unpaid amount falls due. Run hourly for everyone
/// who owes something, and right after a payment is recorded.
/// </summary>
public sealed class CommissionStanding(
    ICommissionRepository commission,
    IAppSettings settings,
    INotificationWriter notifications,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    /// <summary>Checks one professional inside the caller's transaction (locks their row).</summary>
    public async Task ApplyAsync(Guid providerId, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var today = BookingTime.TodayInIndia(now);
        var s = await commission.GetStandingAsync(providerId, today, forUpdate: true, ct).ConfigureAwait(false);
        if (s is null) return;

        var overdue = CommissionRules.Overdue(s.BalancePaise, s.NotYetDuePaise);
        if (overdue > 0)
        {
            if (s.BlockedAt is null)
            {
                await commission.SetBlockedAsync(providerId, now, ct).ConfigureAwait(false);
                await notifications.AddAsync(s.UserId, "commission.blocked", new { amountPaise = overdue }, ct).ConfigureAwait(false);
            }

            return;
        }

        if (s.BlockedAt is not null)
        {
            await commission.SetBlockedAsync(providerId, null, ct).ConfigureAwait(false);
            await notifications.AddAsync(s.UserId, "commission.unblocked", new { }, ct).ConfigureAwait(false);
        }

        if (s.BalancePaise > 0 && s.OldestDueOn is { } due && s.WarnedDueOn != due)
        {
            var warningDays = (int)await settings.GetInt64Async(AppSettingKeys.CommissionWarningDays, ct).ConfigureAwait(false);
            if (today >= due.AddDays(-warningDays))
            {
                await notifications.AddAsync(s.UserId, "commission.payment_due",
                    new { amountPaise = s.DueByOldestPaise, dueOn = due.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture) }, ct)
                    .ConfigureAwait(false);
                await commission.SetWarnedAsync(providerId, due, ct).ConfigureAwait(false);
            }
        }
    }

    /// <summary>Checks everyone who owes something or is blocked, each in their own transaction. Returns how many.</summary>
    public async Task<int> CheckAllAsync(CancellationToken ct)
    {
        var ids = await commission.ListToCheckAsync(ct).ConfigureAwait(false);
        foreach (var id in ids)
        {
            await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
            await ApplyAsync(id, ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }

        return ids.Count;
    }
}
