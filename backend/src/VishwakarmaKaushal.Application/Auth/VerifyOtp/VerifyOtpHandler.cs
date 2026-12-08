using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Referrals;
using VishwakarmaKaushal.Domain.Auth;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Users;

namespace VishwakarmaKaushal.Application.Auth.VerifyOtp;

/// <summary>ReferralCode: optional; used only when this sign-in creates the account.</summary>
public sealed record VerifyOtpCommand(string? Phone, string? Code, ClientType Client, string? UserAgent, string? ReferralCode = null);

/// <summary>
/// Checks the code; on success signs the user in (creating the account on first login).
/// With the fixed code (Otp:Generator=Fixed, never allowed in Production) the code is always accepted:
/// no prior request, expiry or single-use check, so local sign-in never fails with "expired".
/// </summary>
public sealed class VerifyOtpHandler(
    IOtpChallengeRepository challenges,
    IOtpHasher hasher,
    IUserRepository users,
    IRefreshTokenStore refreshTokens,
    IAccessTokenIssuer accessTokens,
    ReferralLifecycle referrals,
    IUnitOfWork unitOfWork,
    IClock clock,
    IOptions<OtpOptions> options)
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

        var code = command.Code?.Trim() ?? string.Empty;
        var otp = options.Value;
        if (otp.UsesFixedCode)
        {
            if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(code), Encoding.UTF8.GetBytes(otp.FixedCode)))
            {
                return AuthErrors.OtpInvalid;
            }
        }
        else
        {
            var checkedCode = await CheckChallengeAsync(phone, code, now, cancellationToken).ConfigureAwait(false);
            if (checkedCode.IsFailure)
            {
                return checkedCode.Error!;
            }
        }

        await using var transaction = await unitOfWork.BeginAsync(cancellationToken).ConfigureAwait(false);

        var existing = await users.GetByPhoneAsync(phone, cancellationToken).ConfigureAwait(false);
        var user = existing ?? await users.CreateCustomerAsync(phone, now, cancellationToken).ConfigureAwait(false);
        if (user.Status != "active")
        {
            return AuthErrors.AccountBlocked;
        }

        if (existing is null)
        {
            await referrals.RecordSignupAsync(user.Id, command.ReferralCode, now, cancellationToken).ConfigureAwait(false);
        }

        await users.RecordLoginAsync(user.Id, now, cancellationToken).ConfigureAwait(false);
        var family = Guid.CreateVersion7(now);
        var refresh = await refreshTokens.IssueAsync(user.Id, family, command.Client, command.UserAgent, now, cancellationToken)
            .ConfigureAwait(false);

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);

        var access = accessTokens.Issue(user.Id, family, user.SecurityStamp, now);
        return new AuthSession(user.Id, access, refresh, IsNewUser: existing is null);
    }

    /// <summary>Real codes: must have been requested, not expired, single use, limited wrong guesses.</summary>
    private async Task<Result> CheckChallengeAsync(PhoneNumber phone, string code, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var challenge = await challenges.GetLatestAsync(phone, cancellationToken).ConfigureAwait(false);
        if (challenge is null)
        {
            return AuthErrors.OtpExpired;
        }

        var verified = challenge.Verify(hasher.Matches(phone, code, challenge.CodeHash), now);

        // Saved even when the guess is wrong, so the attempt counter survives.
        var saved = await challenges.SaveVerificationAsync(challenge, cancellationToken).ConfigureAwait(false);
        if (verified.IsFailure)
        {
            return verified.Error!;
        }

        return saved ? Result.Success() : AuthErrors.OtpExpired; // another request used this code first
    }
}
