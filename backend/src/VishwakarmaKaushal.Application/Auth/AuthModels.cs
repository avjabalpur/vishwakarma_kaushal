namespace VishwakarmaKaushal.Application.Auth;

/// <summary>Web clients receive tokens as httpOnly cookies; mobile clients in the response body.</summary>
public enum ClientType
{
    Web,
    Mobile,
}

public sealed record IssuedToken(string Value, DateTimeOffset ExpiresAt);

/// <summary>Result of a successful login or refresh.</summary>
public sealed record AuthSession(Guid UserId, IssuedToken AccessToken, IssuedToken RefreshToken, bool IsNewUser);

/// <summary>What the API needs to authorize a user, cached per user for a short time.</summary>
public sealed record UserAccess(
    Guid UserId,
    string Status,
    Guid SecurityStamp,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions)
{
    public bool IsActive => Status == "active";
}

public sealed record UserAccount(
    Guid Id,
    string PhoneE164,
    string? DisplayName,
    string PreferredLocale,
    string Status,
    Guid SecurityStamp,
    Guid? HomeRegionId = null,
    bool IsOnboarded = true);
