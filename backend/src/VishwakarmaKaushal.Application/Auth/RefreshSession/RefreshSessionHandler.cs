using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Auth;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Auth.RefreshSession;

public sealed record RefreshSessionCommand(string? RefreshToken, string? UserAgent);

/// <summary>Exchanges a refresh token for a new access + refresh token pair.</summary>
public sealed class RefreshSessionHandler(
    IRefreshTokenStore refreshTokens,
    IUserAccessCache accessCache,
    IAccessTokenIssuer accessTokens,
    IClock clock)
{
    public async Task<Result<AuthSession>> HandleAsync(RefreshSessionCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        if (string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            return AuthErrors.RefreshTokenInvalid;
        }

        var now = clock.UtcNow;
        var rotation = await refreshTokens.RotateAsync(command.RefreshToken, command.UserAgent, now, cancellationToken)
            .ConfigureAwait(false);
        if (rotation.Outcome != RefreshOutcome.Rotated || rotation.NewToken is null)
        {
            return AuthErrors.RefreshTokenInvalid;
        }

        var access = await accessCache.GetAsync(rotation.UserId, cancellationToken).ConfigureAwait(false);
        if (access is null || !access.IsActive)
        {
            await refreshTokens.RevokeFamilyAsync(rotation.SessionFamilyId, now, cancellationToken).ConfigureAwait(false);
            return access is null ? AuthErrors.RefreshTokenInvalid : AuthErrors.AccountBlocked;
        }

        var token = accessTokens.Issue(rotation.UserId, rotation.SessionFamilyId, access.SecurityStamp, now);
        return new AuthSession(rotation.UserId, token, rotation.NewToken, IsNewUser: false);
    }
}
