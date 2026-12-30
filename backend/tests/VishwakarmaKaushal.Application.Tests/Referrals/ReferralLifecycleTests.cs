using VishwakarmaKaushal.Application.Referrals;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Application.Tests.Infrastructure;

namespace VishwakarmaKaushal.Application.Tests.Referrals;

public sealed class ReferralLifecycleTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 6, 0, 0, TimeSpan.Zero);
    private static readonly Guid Referrer = Guid.NewGuid();
    private static readonly Guid Referred = Guid.NewGuid();
    private readonly Stub<IReferralRepository> _referrals = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private ReferralLifecycle Lifecycle => new(_referrals.Port, new FakeSettings(new Dictionary<string, object>
    {
        [AppSettingKeys.ProviderJoiningFeeEnabled] = true,
        [AppSettingKeys.ProviderJoiningFeeAmountPaise] = 999_00L,
    }));

    private void Pending(ReferralRule rule, int earnedThisMonth = 0) => _referrals
        .Returns<(Guid Id, Guid ReferrerId)?>(nameof(IReferralRepository.GetPendingReferralOfAsync), (Guid.NewGuid(), Referrer))
        .Returns(nameof(IReferralRepository.GetPartyAsync), ReferralParties.Provider)
        .Returns<ReferralRule?>(nameof(IReferralRepository.GetRuleAsync), rule)
        .Returns(nameof(IReferralRepository.CountReferrerRewardsThisMonthAsync), earnedThisMonth);

    private static ReferralRule Rule(bool active = true, string referred = RewardKinds.Cash, int? cap = null) =>
        new(ReferralParties.Provider, ReferralParties.Provider, active, RewardKinds.Cash, 100_00, referred, 50_00, cap, Now, null);

    /// <summary>side, kind, amount, status of each reward given.</summary>
    private IEnumerable<(object?, object?, object?, object?)> Rewards =>
        _referrals.CallsTo(nameof(IReferralRepository.AddRewardAsync)).Select(a => (a[2], a[3], a[4], a[5]));

    [Fact]
    public async Task Nobody_can_refer_themselves()
    {
        _referrals.Returns<Guid?>(nameof(IReferralRepository.FindActiveReferrerAsync), Referred);
        await Lifecycle.RecordSignupAsync(Referred, "ABC234", Now, Ct);

        Assert.Empty(_referrals.CallsTo(nameof(IReferralRepository.CreateReferralAsync)));
    }

    [Fact]
    public async Task Both_sides_are_rewarded_when_a_referral_qualifies()
    {
        Pending(Rule());
        await Lifecycle.QualifyAsync(Referred, ReferralParties.Provider, Guid.NewGuid(), Now, Ct);

        Assert.Equal([("referrer", RewardKinds.Cash, 100_00L, RewardStatuses.Earned), ("referred", RewardKinds.Cash, 50_00L, RewardStatuses.Earned)],
            Rewards);
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public async Task The_monthly_limit_stops_only_the_referrers_reward(int earned, bool referrerRewarded)
    {
        Pending(Rule(cap: 2), earned);
        await Lifecycle.QualifyAsync(Referred, ReferralParties.Provider, Guid.NewGuid(), Now, Ct);

        Assert.Equal(referrerRewarded, Rewards.Any(r => (string?)r.Item1 == "referrer"));
        Assert.Contains(Rewards, r => (string?)r.Item1 == "referred");
    }

    [Fact]
    public async Task A_fee_waiver_waives_the_current_joining_fee()
    {
        Pending(Rule(referred: RewardKinds.FeeWaiver));

        Assert.True(await Lifecycle.WaivesJoiningFeeAsync(Referred, Ct));
        await Lifecycle.QualifyAsync(Referred, ReferralParties.Provider, Guid.NewGuid(), Now, Ct);

        Assert.Single(_referrals.CallsTo(nameof(IReferralRepository.WaiveJoiningFeeAsync)));
        Assert.Contains(("referred", RewardKinds.FeeWaiver, 999_00L, RewardStatuses.Used), Rewards);
    }

    [Fact]
    public async Task A_switched_off_rule_gives_nothing()
    {
        Pending(Rule(active: false, referred: RewardKinds.FeeWaiver));

        Assert.False(await Lifecycle.WaivesJoiningFeeAsync(Referred, Ct));
        await Lifecycle.QualifyAsync(Referred, ReferralParties.Provider, Guid.NewGuid(), Now, Ct);
        Assert.Empty(Rewards);
    }

    [Theory]
    [InlineData(120_00, 120_00, 2)]
    [InlineData(100_00, 100_00, 1)]
    [InlineData(500_00, 150_00, 2)]
    [InlineData(0, 0, 0)]
    public async Task Credit_is_used_oldest_first_and_never_more_than_the_bill(long bill, long used, int creditsTouched)
    {
        _referrals.Returns<IReadOnlyList<(Guid Id, long RemainingPaise)>>(nameof(IReferralRepository.LockAvailableCreditAsync),
            [(Guid.NewGuid(), 100_00), (Guid.NewGuid(), 50_00)]);

        Assert.Equal(used, await Lifecycle.UseBookingCreditAsync(Referred, Guid.NewGuid(), bill, Now, Ct));
        var uses = _referrals.CallsTo(nameof(IReferralRepository.UseCreditAsync));
        Assert.Equal(creditsTouched, uses.Count);
        Assert.Equal(used, uses.Sum(u => (long)u[2]!));
    }

    [Fact]
    public void Customers_never_get_cash() => Assert.All([true, false],
        referred => Assert.DoesNotContain(RewardKinds.Cash, RewardKinds.AllowedFor(ReferralParties.Customer, referred)));
}
