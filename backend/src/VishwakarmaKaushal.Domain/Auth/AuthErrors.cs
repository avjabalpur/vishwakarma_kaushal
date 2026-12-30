using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Domain.Auth;

/// <summary>Login errors. Codes are stable and translated by the apps (errors.auth.*).</summary>
public static class AuthErrors
{
    public static readonly Error OtpInvalid =
        Error.Validation("auth.otp_invalid", "The code is incorrect.");

    public static readonly Error OtpExpired =
        Error.Validation("auth.otp_expired", "The code has expired. Request a new one.");

    public static readonly Error OtpTooManyAttempts =
        Error.TooManyRequests("auth.otp_too_many_attempts", "Too many wrong attempts. Request a new code.");

    public static readonly Error ReferralUnknown =
        Error.Validation("auth.referral_unknown", "This referral code does not exist. Check it, or leave it empty.");

    public static readonly Error OtpResendTooSoon =
        Error.TooManyRequests("auth.otp_resend_too_soon", "Please wait before requesting another code.");

    public static readonly Error OtpHourlyLimit =
        Error.TooManyRequests("auth.otp_hourly_limit", "Too many codes requested. Try again later.");

    public static readonly Error AccountBlocked =
        Error.Forbidden("auth.account_blocked", "This account is blocked. Contact support.");

    public static readonly Error RefreshTokenInvalid =
        Error.Unauthorized("auth.refresh_invalid", "Your session has ended. Please sign in again.");
}
