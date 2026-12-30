using VishwakarmaKaushal.Application.Commission;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Application.Tests.Infrastructure;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Application.Tests.Commission;

public sealed class CommissionStandingTests
{
    // 23:00 UTC on 30 December is already 31 December in India.
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 23, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly Today = new(2026, 12, 31);
    private static readonly Guid Provider = Guid.NewGuid();
    private static readonly Guid User = Guid.NewGuid();

    private readonly Stub<ICommissionRepository> _commission = new();
    private readonly Stub<INotificationWriter> _notifications = new();
    private readonly FakeUnitOfWork _unitOfWork = new();
    private readonly FakeSettings _settings = new(new Dictionary<string, object>
    {
        [AppSettingKeys.CommissionRateIndividualBps] = 500L,
        [AppSettingKeys.CommissionRateBusinessBps] = 400L,
        [AppSettingKeys.CommissionMinPaise] = 20_00L,
        [AppSettingKeys.CommissionMaxPaise] = 2000_00L,
        [AppSettingKeys.CommissionDueDays] = 3L,
        [AppSettingKeys.CommissionWarningDays] = 1L,
    });

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private CommissionStanding Standing => new(_commission.Port, _settings, _notifications.Port, _unitOfWork, new FixedClock(Now));

    private void Owes(long balance, long notYetDue, DateOnly? dueOn = null, bool blocked = false, DateOnly? warned = null) =>
        _commission.Returns<CommissionStandingRow?>(nameof(ICommissionRepository.GetStandingAsync), new CommissionStandingRow(Provider, User,
            AccountTypes.Individual, balance, notYetDue, dueOn, balance, blocked ? Now.AddDays(-1) : null, warned));

    private IEnumerable<object?> Sent => _notifications.Calls.Select(c => c.Args[1]);

    [Fact]
    public async Task An_overdue_amount_pauses_new_bookings_and_tells_the_professional_once()
    {
        Owes(balance: 250_00, notYetDue: 0);
        await Standing.ApplyAsync(Provider, Ct);

        Assert.Equal(Now, Assert.Single(_commission.CallsTo(nameof(ICommissionRepository.SetBlockedAsync)))[1]);
        Assert.Equal(["commission.blocked"], Sent);
        Assert.Equal(Today, _commission.CallsTo(nameof(ICommissionRepository.GetStandingAsync))[0][1]); // the Indian date

        _commission.Calls.Clear();
        Owes(balance: 250_00, notYetDue: 0, blocked: true);
        await Standing.ApplyAsync(Provider, Ct);

        Assert.Empty(_commission.CallsTo(nameof(ICommissionRepository.SetBlockedAsync)));
        Assert.Single(_notifications.Calls);
    }

    [Fact]
    public async Task Paying_lifts_the_pause()
    {
        Owes(balance: 0, notYetDue: 0, blocked: true);
        await Standing.ApplyAsync(Provider, Ct);

        Assert.Null(Assert.Single(_commission.CallsTo(nameof(ICommissionRepository.SetBlockedAsync)))[1]);
        Assert.Equal(["commission.unblocked"], Sent);
    }

    [Theory]
    [InlineData(2, false)]
    [InlineData(1, true)]
    [InlineData(0, true)]
    public async Task The_reminder_goes_out_one_day_before_the_due_date(int daysLeft, bool reminded)
    {
        Owes(balance: 250_00, notYetDue: 250_00, dueOn: Today.AddDays(daysLeft));
        await Standing.ApplyAsync(Provider, Ct);

        Assert.Equal(reminded ? ["commission.payment_due"] : [], Sent);
        Assert.Empty(_commission.CallsTo(nameof(ICommissionRepository.SetBlockedAsync)));
    }

    [Fact]
    public async Task The_reminder_is_not_repeated_for_the_same_due_date()
    {
        Owes(balance: 250_00, notYetDue: 250_00, dueOn: Today, warned: Today);
        await Standing.ApplyAsync(Provider, Ct);

        Assert.Empty(_notifications.Calls);
    }

    [Fact]
    public async Task The_hourly_check_gives_each_professional_their_own_transaction()
    {
        Owes(balance: 0, notYetDue: 0);
        _commission.Returns<IReadOnlyList<Guid>>(nameof(ICommissionRepository.ListToCheckAsync), [Provider, Guid.NewGuid()]);

        Assert.Equal(2, await Standing.CheckAllAsync(Ct));
        Assert.Equal(2, _unitOfWork.Committed);
    }

    [Theory]
    [InlineData(AccountTypes.Individual, 500, 250_00)]
    [InlineData(AccountTypes.Business, 400, 200_00)]
    public async Task Completing_a_booking_charges_the_rate_of_the_account_type(string accountType, int rate, long fee)
    {
        await new CommissionCharging(_commission.Port, _settings, Standing)
            .ChargeAsync(Guid.NewGuid(), Provider, accountType, totalPaise: 5200_00, visitChargePaise: 200_00, 0, 0, Now, Ct);

        var charge = Assert.IsType<CommissionCharge>(Assert.Single(_commission.CallsTo(nameof(ICommissionRepository.ChargeAsync)))[0]);
        Assert.Equal((5000_00L, rate, fee, Today.AddDays(3)), (charge.BasePaise, charge.RateBps, charge.AmountPaise, charge.DueOn));
    }

    [Fact]
    public async Task A_visit_only_booking_is_not_charged()
    {
        await new CommissionCharging(_commission.Port, _settings, Standing)
            .ChargeAsync(Guid.NewGuid(), Provider, AccountTypes.Individual, 200_00, 200_00, 0, 0, Now, Ct);

        Assert.Empty(_commission.Calls);
    }

    [Fact]
    public async Task Discounts_the_platform_pays_are_credited_and_can_lift_a_pause_at_once()
    {
        Owes(balance: 0, notYetDue: 0, blocked: true);
        await new CommissionCharging(_commission.Port, _settings, Standing)
            .ChargeAsync(Guid.NewGuid(), Provider, AccountTypes.Individual, 5000_00, 0, 100_00, 50_00, Now, Ct);

        var charge = Assert.IsType<CommissionCharge>(_commission.CallsTo(nameof(ICommissionRepository.ChargeAsync))[0][0]);
        Assert.Equal((100_00L, 50_00L), (charge.OfferCreditPaise, charge.ReferralCreditPaise));
        Assert.Equal(["commission.unblocked"], Sent);
    }
}
