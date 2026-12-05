using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Users;

namespace VishwakarmaKaushal.Domain.Auth;

/// <summary>
/// One OTP sent to a phone number. Holds only the hash of the code.
/// Rules: valid for a short time, single use, and at most <see cref="MaxAttempts"/> wrong guesses.
/// </summary>
public sealed class OtpChallenge
{
    public const int MaxAttempts = 5;

    private OtpChallenge(Guid id, PhoneNumber phone, string codeHash, int attempts,
        DateTimeOffset createdAt, DateTimeOffset expiresAt, DateTimeOffset? consumedAt)
    {
        Id = id;
        Phone = phone;
        CodeHash = codeHash;
        Attempts = attempts;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
        ConsumedAt = consumedAt;
    }

    public Guid Id { get; }

    public PhoneNumber Phone { get; }

    public string CodeHash { get; }

    public int Attempts { get; private set; }

    public DateTimeOffset CreatedAt { get; }

    public DateTimeOffset ExpiresAt { get; }

    public DateTimeOffset? ConsumedAt { get; private set; }

    public static OtpChallenge Create(PhoneNumber phone, string codeHash, DateTimeOffset now, TimeSpan lifetime) =>
        new(Guid.CreateVersion7(now), phone, codeHash, 0, now, now + lifetime, null);

    public static OtpChallenge Restore(Guid id, PhoneNumber phone, string codeHash, int attempts,
        DateTimeOffset createdAt, DateTimeOffset expiresAt, DateTimeOffset? consumedAt) =>
        new(id, phone, codeHash, attempts, createdAt, expiresAt, consumedAt);

    /// <summary>
    /// Checks a guess. <paramref name="codeMatches"/> is computed by the caller with a constant-time comparison.
    /// A wrong guess uses up one attempt; a correct one consumes the challenge.
    /// </summary>
    public Result Verify(bool codeMatches, DateTimeOffset now)
    {
        if (ConsumedAt is not null || now >= ExpiresAt)
        {
            return AuthErrors.OtpExpired;
        }

        if (Attempts >= MaxAttempts)
        {
            return AuthErrors.OtpTooManyAttempts;
        }

        if (!codeMatches)
        {
            Attempts++;
            return Attempts >= MaxAttempts ? AuthErrors.OtpTooManyAttempts : AuthErrors.OtpInvalid;
        }

        ConsumedAt = now;
        return Result.Success();
    }
}
