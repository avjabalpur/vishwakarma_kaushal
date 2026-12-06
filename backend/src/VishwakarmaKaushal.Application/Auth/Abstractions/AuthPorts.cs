using VishwakarmaKaushal.Domain.Auth;
using VishwakarmaKaushal.Domain.Users;

namespace VishwakarmaKaushal.Application.Auth.Abstractions;

/// <summary>Creates OTP codes (fixed 010101 for now; random once a sender exists).</summary>
public interface IOtpCodeGenerator
{
    string Generate();
}

/// <summary>Delivers a code to the user (no-op for now; SMS/WhatsApp later).</summary>
public interface IOtpSender
{
    Task SendAsync(PhoneNumber phone, string code, CancellationToken cancellationToken);
}

/// <summary>Keyed hash of an OTP, so a database leak does not reveal live codes.</summary>
public interface IOtpHasher
{
    string Hash(PhoneNumber phone, string code);

    /// <summary>Constant-time comparison.</summary>
    bool Matches(PhoneNumber phone, string code, string hash);
}

public interface IOtpChallengeRepository
{
    Task<OtpChallenge?> GetLatestAsync(PhoneNumber phone, CancellationToken cancellationToken);

    Task<int> CountCreatedSinceAsync(PhoneNumber phone, DateTimeOffset since, CancellationToken cancellationToken);

    Task AddAsync(OtpChallenge challenge, string? requestIp, CancellationToken cancellationToken);

    /// <summary>
    /// Saves attempts and consumption. Returns false if the challenge was consumed concurrently by another request,
    /// so the same code can never log in twice.
    /// </summary>
    Task<bool> SaveVerificationAsync(OtpChallenge challenge, CancellationToken cancellationToken);
}

public interface IUserRepository
{
    Task<UserAccount?> GetByPhoneAsync(PhoneNumber phone, CancellationToken cancellationToken);

    Task<UserAccount?> GetByIdAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Creates a user with the customer role.</summary>
    Task<UserAccount> CreateCustomerAsync(PhoneNumber phone, DateTimeOffset now, CancellationToken cancellationToken);

    Task RecordLoginAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);

    Task UpdateSettingsAsync(Guid userId, string displayName, string preferredLocale, CancellationToken cancellationToken);

    Task<UserAccess?> GetAccessAsync(Guid userId, CancellationToken cancellationToken);

    /// <summary>Sets a new security stamp: every access token issued before this stops working.</summary>
    Task RotateSecurityStampAsync(Guid userId, CancellationToken cancellationToken);
}

/// <summary>Short-lived per-user cache of <see cref="UserAccess"/> used on every authenticated request.</summary>
public interface IUserAccessCache
{
    Task<UserAccess?> GetAsync(Guid userId, CancellationToken cancellationToken);

    Task InvalidateAsync(Guid userId, CancellationToken cancellationToken);
}

public interface IAccessTokenIssuer
{
    IssuedToken Issue(Guid userId, Guid sessionFamilyId, Guid securityStamp, DateTimeOffset now);
}

public enum RefreshOutcome
{
    Rotated,
    Invalid,
    ReuseDetected,
}

public sealed record RefreshRotation(RefreshOutcome Outcome, Guid UserId, Guid SessionFamilyId, IssuedToken? NewToken);

public interface IRefreshTokenStore
{
    Task<IssuedToken> IssueAsync(Guid userId, Guid sessionFamilyId, ClientType client, string? userAgent,
        DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Exchanges a refresh token for a new one. Reusing a rotated token revokes the whole family.</summary>
    Task<RefreshRotation> RotateAsync(string refreshToken, string? userAgent, DateTimeOffset now, CancellationToken cancellationToken);

    Task RevokeFamilyAsync(Guid sessionFamilyId, DateTimeOffset now, CancellationToken cancellationToken);

    Task RevokeFamilyOfTokenAsync(string refreshToken, DateTimeOffset now, CancellationToken cancellationToken);

    Task RevokeAllForUserAsync(Guid userId, DateTimeOffset now, CancellationToken cancellationToken);
}
