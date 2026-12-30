using Microsoft.Extensions.Options;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Auth.VerifyOtp;
using VishwakarmaKaushal.Application.Referrals;
using VishwakarmaKaushal.Application.Tests.Infrastructure;
using VishwakarmaKaushal.Domain.Auth;
using VishwakarmaKaushal.Domain.Users;

namespace VishwakarmaKaushal.Application.Tests.Auth;

public sealed class VerifyOtpHandlerTests
{
    private const string Phone = "9876543210";
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 6, 0, 0, TimeSpan.Zero);

    private readonly Stub<IOtpChallengeRepository> _challenges = new();
    private readonly Stub<IOtpHasher> _hasher = new Stub<IOtpHasher>()
        .ReturnsNow(nameof(IOtpHasher.Matches), args => (string)args[1]! == "482913");
    private readonly Stub<IUserRepository> _users = new();
    private readonly Stub<IRefreshTokenStore> _refreshTokens = new Stub<IRefreshTokenStore>()
        .Returns(nameof(IRefreshTokenStore.IssueAsync), new IssuedToken("refresh", Now.AddDays(30)));
    private readonly Stub<IAccessTokenIssuer> _accessTokens = new Stub<IAccessTokenIssuer>()
        .ReturnsNow(nameof(IAccessTokenIssuer.Issue), _ => new IssuedToken("access", Now.AddMinutes(15)));
    private readonly Stub<IReferralRepository> _referrals = new();
    private readonly FakeUnitOfWork _unitOfWork = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private VerifyOtpHandler Handler(string generator) => new(_challenges.Port, _hasher.Port, _users.Port, _refreshTokens.Port,
        _accessTokens.Port, new ReferralLifecycle(_referrals.Port, new FakeSettings([])), _unitOfWork, new FixedClock(Now),
        Options.Create(new OtpOptions { Generator = generator }));

    private static VerifyOtpCommand Command(string code, string? referralCode = null) =>
        new(Phone, code, ClientType.Mobile, UserAgent: null, referralCode);

    private static UserAccount Account(string status = "active") =>
        new(Guid.NewGuid(), "+91" + Phone, "Ramesh", "en", status, Guid.NewGuid());

    private OtpChallenge WaitingChallenge()
    {
        var challenge = OtpChallenge.Create(PhoneNumber.Parse(Phone).Value, "hash", Now, TimeSpan.FromMinutes(5));
        _challenges.Returns<OtpChallenge?>(nameof(IOtpChallengeRepository.GetLatestAsync), challenge)
            .Returns(nameof(IOtpChallengeRepository.SaveVerificationAsync), true);
        return challenge;
    }

    [Fact]
    public async Task The_fixed_code_signs_in_without_a_request()
    {
        var user = Account();
        _users.Returns<UserAccount?>(nameof(IUserRepository.GetByPhoneAsync), user);

        var result = await Handler("Fixed").HandleAsync(Command(" 010101 "), Ct);

        Assert.True(result.IsSuccess);
        Assert.Equal(user.Id, result.Value.UserId);
        Assert.False(result.Value.IsNewUser);
        Assert.Empty(_challenges.Calls);
        Assert.Equal(1, _unitOfWork.Committed);
    }

    [Theory]
    [InlineData("010102")]
    [InlineData("")]
    public async Task A_wrong_fixed_code_never_reaches_the_account(string code)
    {
        var result = await Handler("Fixed").HandleAsync(Command(code), Ct);

        Assert.Equal(AuthErrors.OtpInvalid, result.Error);
        Assert.Empty(_users.Calls);
    }

    [Fact]
    public async Task With_real_codes_the_fixed_code_does_not_work()
    {
        var challenge = WaitingChallenge();

        var result = await Handler("Random").HandleAsync(Command("010101"), Ct);

        Assert.Equal(AuthErrors.OtpInvalid, result.Error);
        Assert.Equal(1, challenge.Attempts);
        Assert.Single(_challenges.CallsTo(nameof(IOtpChallengeRepository.SaveVerificationAsync))); // the wrong guess is counted
        Assert.Empty(_users.Calls);
    }

    [Fact]
    public async Task With_real_codes_a_code_must_have_been_requested()
    {
        _challenges.Returns<OtpChallenge?>(nameof(IOtpChallengeRepository.GetLatestAsync), (OtpChallenge?)null);

        Assert.Equal(AuthErrors.OtpExpired, (await Handler("Random").HandleAsync(Command("482913"), Ct)).Error);
    }

    [Fact]
    public async Task A_code_used_by_another_request_at_the_same_moment_does_not_sign_in_twice()
    {
        WaitingChallenge();
        _challenges.Returns(nameof(IOtpChallengeRepository.SaveVerificationAsync), false);

        Assert.Equal(AuthErrors.OtpExpired, (await Handler("Random").HandleAsync(Command("482913"), Ct)).Error);
        Assert.Empty(_users.Calls);
    }

    [Fact]
    public async Task A_blocked_account_gets_no_session()
    {
        _users.Returns<UserAccount?>(nameof(IUserRepository.GetByPhoneAsync), Account("blocked"));

        var result = await Handler("Fixed").HandleAsync(Command("010101"), Ct);

        Assert.Equal(AuthErrors.AccountBlocked, result.Error);
        Assert.Empty(_refreshTokens.Calls);
        Assert.Equal(0, _unitOfWork.Committed);
    }

    [Fact]
    public async Task A_first_sign_in_creates_the_account_and_remembers_who_invited_them()
    {
        var created = Account();
        var referrer = Guid.NewGuid();
        _users.Returns<UserAccount?>(nameof(IUserRepository.GetByPhoneAsync), (UserAccount?)null)
            .Returns(nameof(IUserRepository.CreateCustomerAsync), created);
        _referrals.Returns<Guid?>(nameof(IReferralRepository.FindActiveReferrerAsync), referrer);

        var result = await Handler("Fixed").HandleAsync(Command("010101", "abc234"), Ct);

        Assert.True(result.Value.IsNewUser);
        var referral = Assert.Single(_referrals.CallsTo(nameof(IReferralRepository.CreateReferralAsync)));
        Assert.Equal(referrer, referral[0]);
        Assert.Equal(created.Id, referral[1]);
    }

    [Fact]
    public async Task A_referral_code_is_ignored_for_an_existing_account()
    {
        _users.Returns<UserAccount?>(nameof(IUserRepository.GetByPhoneAsync), Account());

        Assert.True((await Handler("Fixed").HandleAsync(Command("010101", "ABC234"), Ct)).IsSuccess);
        Assert.Empty(_referrals.Calls);
    }
}
