using VishwakarmaKaushal.Application.Bookings;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Application.Commission;

/// <summary>
/// Charges the platform's commission when a booking is completed, inside the completion transaction: a share of the
/// work amount (total without the visit charge, before platform-funded discounts) at the rate for the professional's
/// account type, within the minimum and maximum. The platform funds welcome offers and referral credit, so those are
/// credited to the professional.
/// </summary>
public sealed class CommissionCharging(ICommissionRepository commission, IAppSettings settings, CommissionStanding standing)
{
    public async Task ChargeAsync(Guid bookingId, Guid providerId, string accountType, long totalPaise, long visitChargePaise,
        long offerDiscountPaise, long creditPaise, DateTimeOffset now, CancellationToken ct)
    {
        var business = accountType == AccountTypes.Business;
        var rate = (int)await settings.GetInt64Async(
            business ? AppSettingKeys.CommissionRateBusinessBps : AppSettingKeys.CommissionRateIndividualBps, ct).ConfigureAwait(false);
        var min = await settings.GetInt64Async(AppSettingKeys.CommissionMinPaise, ct).ConfigureAwait(false);
        var max = await settings.GetInt64Async(AppSettingKeys.CommissionMaxPaise, ct).ConfigureAwait(false);
        var dueDays = (int)await settings.GetInt64Async(AppSettingKeys.CommissionDueDays, ct).ConfigureAwait(false);

        var basePaise = CommissionRules.WorkAmount(totalPaise, visitChargePaise);
        var amount = CommissionRules.Calculate(basePaise, rate, min, max);
        if (basePaise == 0 && offerDiscountPaise <= 0 && creditPaise <= 0) return;

        await commission.ChargeAsync(new CommissionCharge(bookingId, providerId, business ? AccountTypes.Business : AccountTypes.Individual,
            basePaise, rate, min, max, amount, BookingTime.TodayInIndia(now).AddDays(dueDays), Math.Max(0, offerDiscountPaise),
            Math.Max(0, creditPaise), now), ct).ConfigureAwait(false);

        // Credits lower the balance and may clear an overdue amount: lift a block now rather than at the hourly check.
        if (offerDiscountPaise > 0 || creditPaise > 0) await standing.ApplyAsync(providerId, ct).ConfigureAwait(false);
    }
}
