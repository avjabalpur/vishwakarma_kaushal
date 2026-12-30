using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Auth.RefreshSession;
using VishwakarmaKaushal.Application.Tests.Infrastructure;
using VishwakarmaKaushal.Domain.Auth;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Tests.Auth;

public sealed class RefreshSessionHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 6, 0, 0, TimeSpan.Zero);
    private readonly Guid _userId = Guid.NewGuid();
    private readonly Guid _family = Guid.NewGuid();
    private readonly Stub<IRefreshTokenStore> _tokens = new();
    private readonly Stub<IUserAccessCache> _access = new();

    private Task<Result<AuthSession>> RefreshAsync(string? token, RefreshOutcome outcome = RefreshOutcome.Rotated, string status = "active")
    {
        _tokens.Returns(nameof(IRefreshTokenStore.RotateAsync), new RefreshRotation(outcome, _userId, _family,
            outcome == RefreshOutcome.Rotated ? new IssuedToken("new refresh", Now.AddDays(30)) : null));
        _access.Returns<UserAccess?>(nameof(IUserAccessCache.GetAsync), new UserAccess(_userId, status, Guid.NewGuid(), [], []));
        var issuer = new Stub<IAccessTokenIssuer>().ReturnsNow(nameof(IAccessTokenIssuer.Issue), _ => new IssuedToken("access", Now.AddMinutes(15)));
        return new RefreshSessionHandler(_tokens.Port, _access.Port, issuer.Port, new FixedClock(Now))
            .HandleAsync(new RefreshSessionCommand(token, null), TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task A_good_token_gives_a_new_pair()
    {
        var session = (await RefreshAsync("old")).Value;

        Assert.Equal("access", session.AccessToken.Value);
        Assert.Equal("new refresh", session.RefreshToken.Value);
    }

    [Theory]
    [InlineData(null, RefreshOutcome.Rotated)]
    [InlineData(" ", RefreshOutcome.Rotated)]
    [InlineData("old", RefreshOutcome.Invalid)]
    [InlineData("old", RefreshOutcome.ReuseDetected)]
    public async Task A_missing_wrong_or_reused_token_ends_the_session(string? token, RefreshOutcome outcome) =>
        Assert.Equal(AuthErrors.RefreshTokenInvalid, (await RefreshAsync(token, outcome)).Error);

    [Fact]
    public async Task Blocking_someone_ends_their_session_at_the_next_refresh()
    {
        Assert.Equal(AuthErrors.AccountBlocked, (await RefreshAsync("old", status: "blocked")).Error);
        Assert.Equal(_family, Assert.Single(_tokens.CallsTo(nameof(IRefreshTokenStore.RevokeFamilyAsync)))[0]);
    }
}
