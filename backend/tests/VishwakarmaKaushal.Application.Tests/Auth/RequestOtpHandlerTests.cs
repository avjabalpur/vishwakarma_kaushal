using Microsoft.Extensions.Options;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Auth.RequestOtp;
using VishwakarmaKaushal.Application.Referrals;
using VishwakarmaKaushal.Application.Tests.Infrastructure;
using VishwakarmaKaushal.Domain.Auth;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Users;

namespace VishwakarmaKaushal.Application.Tests.Auth;

public sealed class RequestOtpHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 6, 0, 0, TimeSpan.Zero);

    private readonly Stub<IOtpChallengeRepository> _challenges = new Stub<IOtpChallengeRepository>()
        .Returns<OtpChallenge?>(nameof(IOtpChallengeRepository.GetLatestAsync), (OtpChallenge?)null)
        .Returns(nameof(IOtpChallengeRepository.CountCreatedSinceAsync), 0);
    private readonly Stub<IOtpSender> _sender = new();
    private readonly Stub<IReferralRepository> _referrals = new Stub<IReferralRepository>()
        .Returns<Guid?>(nameof(IReferralRepository.FindActiveReferrerAsync), (Guid?)null);

    private Task<Result<OtpRequested>> RequestAsync(string? phone = "9876543210", string? referralCode = null) =>
        new RequestOtpHandler(_challenges.Port,
                new Stub<IOtpCodeGenerator>().ReturnsNow(nameof(IOtpCodeGenerator.Generate), _ => "482913").Port,
                new Stub<IOtpHasher>().ReturnsNow(nameof(IOtpHasher.Hash), _ => "hashed").Port,
                _sender.Port, _referrals.Port, new FixedClock(Now), Options.Create(new OtpOptions()))
            .HandleAsync(new RequestOtpCommand(phone, RequestIp: null, referralCode), TestContext.Current.CancellationToken);

    private void LastCodeSent(TimeSpan ago) => _challenges.Returns<OtpChallenge?>(nameof(IOtpChallengeRepository.GetLatestAsync),
        OtpChallenge.Create(PhoneNumber.Parse("9876543210").Value, "hash", Now - ago, TimeSpan.FromMinutes(5)));

    [Fact]
    public async Task The_code_is_sent_and_only_its_hash_is_stored()
    {
        Assert.True((await RequestAsync()).IsSuccess);

        Assert.Equal("482913", Assert.Single(_sender.CallsTo(nameof(IOtpSender.SendAsync)))[1]);
        var stored = Assert.IsType<OtpChallenge>(Assert.Single(_challenges.CallsTo(nameof(IOtpChallengeRepository.AddAsync)))[0]);
        Assert.Equal("hashed", stored.CodeHash);
    }

    [Theory]
    [InlineData("ABC234")]     // well formed, but nobody's
    [InlineData("nonsense!")]
    public async Task An_unknown_referral_code_is_refused_before_the_account_exists(string code)
    {
        Assert.Equal(AuthErrors.ReferralUnknown, (await RequestAsync(referralCode: code)).Error);
        Assert.Empty(_sender.Calls);
    }

    [Fact]
    public async Task A_second_code_must_wait_for_the_resend_time()
    {
        LastCodeSent(TimeSpan.FromSeconds(29));
        Assert.Equal(AuthErrors.OtpResendTooSoon, (await RequestAsync()).Error);

        LastCodeSent(TimeSpan.FromSeconds(30));
        Assert.True((await RequestAsync()).IsSuccess);
    }

    [Fact]
    public async Task There_is_an_hourly_limit_for_each_number()
    {
        _challenges.Returns(nameof(IOtpChallengeRepository.CountCreatedSinceAsync), new OtpOptions().MaxRequestsPerHour);

        Assert.Equal(AuthErrors.OtpHourlyLimit, (await RequestAsync()).Error);
        Assert.Empty(_sender.Calls);
    }

    [Fact]
    public async Task A_wrong_number_is_refused() => Assert.Equal(PhoneErrors.Invalid, (await RequestAsync("12345")).Error);
}
