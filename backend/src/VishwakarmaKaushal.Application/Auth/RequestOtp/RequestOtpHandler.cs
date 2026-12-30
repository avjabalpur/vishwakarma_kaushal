using Microsoft.Extensions.Options;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Referrals;
using VishwakarmaKaushal.Domain.Auth;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Users;

namespace VishwakarmaKaushal.Application.Auth.RequestOtp;

/// <summary>ReferralCode: optional; checked here so a mistyped code can be corrected before the account is created.</summary>
public sealed record RequestOtpCommand(string? Phone, string? RequestIp, string? ReferralCode = null);

public sealed record OtpRequested(int ExpiresInSeconds, int ResendAfterSeconds);

/// <summary>Creates and "sends" a login code. Whether the number has an account is never revealed.</summary>
public sealed class RequestOtpHandler(
    IOtpChallengeRepository challenges,
    IOtpCodeGenerator codeGenerator,
    IOtpHasher hasher,
    IOtpSender sender,
    IReferralRepository referrals,
    IClock clock,
    IOptions<OtpOptions> options)
{
    public async Task<Result<OtpRequested>> HandleAsync(RequestOtpCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var settings = options.Value;

        var parsed = PhoneNumber.Parse(command.Phone);
        if (parsed.IsFailure)
        {
            return parsed.Error!;
        }

        var phone = parsed.Value;
        var now = clock.UtcNow;

        if (!string.IsNullOrWhiteSpace(command.ReferralCode)
            && (ShortCodes.Normalize(command.ReferralCode) is not { } referralCode
                || await referrals.FindActiveReferrerAsync(referralCode, cancellationToken).ConfigureAwait(false) is null))
        {
            return AuthErrors.ReferralUnknown;
        }

        var latest = await challenges.GetLatestAsync(phone, cancellationToken).ConfigureAwait(false);
        if (latest is not null && now - latest.CreatedAt < TimeSpan.FromSeconds(settings.ResendCooldownSeconds))
        {
            return AuthErrors.OtpResendTooSoon;
        }

        var recent = await challenges.CountCreatedSinceAsync(phone, now.AddHours(-1), cancellationToken).ConfigureAwait(false);
        if (recent >= settings.MaxRequestsPerHour)
        {
            return AuthErrors.OtpHourlyLimit;
        }

        var code = codeGenerator.Generate();
        var challenge = OtpChallenge.Create(phone, hasher.Hash(phone, code), now, TimeSpan.FromSeconds(settings.CodeLifetimeSeconds));
        await challenges.AddAsync(challenge, command.RequestIp, cancellationToken).ConfigureAwait(false);
        await sender.SendAsync(phone, code, cancellationToken).ConfigureAwait(false);

        return new OtpRequested(settings.CodeLifetimeSeconds, settings.ResendCooldownSeconds);
    }
}
