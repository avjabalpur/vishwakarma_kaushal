using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Auth;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Users;

namespace VishwakarmaKaushal.Application.Auth.VerifyOtp;

public sealed record VerifyOtpCommand(string? Phone, string? Code, ClientType Client, string? UserAgent);

/// <summary>Checks the code; on success signs the user in (creating the account on first login).</summary>
public sealed class VerifyOtpHandler(
    IOtpChallengeRepository challenges,
    IOtpHasher hasher,
    IUserRepository users,
    IRefreshTokenStore refreshTokens,
    IAccessTokenIssuer accessTokens,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task<Result<AuthSession>> HandleAsync(VerifyOtpCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var parsed = PhoneNumber.Parse(command.Phone);
        if (parsed.IsFailure)
        {
            return parsed.Error!;
        }

        var phone = parsed.Value;
        var now = clock.UtcNow;

        var challenge = await challenges.GetLatestAsync(phone, cancellationToken).ConfigureAwait(false);
        if (challenge is null)
        {
            return AuthErrors.OtpExpired;
        }

        var matches = hasher.Matches(phone, command.Code?.Trim() ?? string.Empty, challenge.CodeHash);
        var verified = challenge.Verify(matches, now);

        // Saved even when the guess is wrong, so the attempt counter survives.
        var saved = await challenges.SaveVerificationAsync(challenge, cancellationToken).ConfigureAwait(false);
        if (verified.IsFailure)
        {
            return verified.Error!;
        }

        if (!saved)
        {
            return AuthErrors.OtpExpired; // another request used this code first
        }

        await using var transaction = await unitOfWork.BeginAsync(cancellationToken).ConfigureAwait(false);

        var existing = await users.GetByPhoneAsync(phone, cancellationToken).ConfigureAwait(false);
        var user = existing ?? await users.CreateCustomerAsync(phone, now, cancellationToken).ConfigureAwait(false);
        if (user.Status != "active")
        {
            return AuthErrors.AccountBlocked;
        }

        await users.RecordLoginAsync(user.Id, now, cancellationToken).ConfigureAwait(false);
        var family = Guid.CreateVersion7(now);
        var refresh = await refreshTokens.IssueAsync(user.Id, family, command.Client, command.UserAgent, now, cancellationToken)
            .ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        var access = accessTokens.Issue(user.Id, family, user.SecurityStamp, now);
        return new AuthSession(user.Id, access, refresh, IsNewUser: existing is null);
    }
}
