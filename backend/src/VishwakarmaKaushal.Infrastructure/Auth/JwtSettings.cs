namespace VishwakarmaKaushal.Infrastructure.Auth;

/// <summary>Settings from the "Auth:Jwt" configuration section.</summary>
public sealed class JwtSettings
{
    public const string SectionName = "Auth:Jwt";

    public string Issuer { get; init; } = "https://api.vishwakarmakaushal.com";

    public string Audience { get; init; } = "vishwakarma-kaushal";

    public int AccessTokenMinutes { get; init; } = 15;

    public int RefreshTokenDays { get; init; } = 30;

    /// <summary>
    /// Seconds after a refresh token is rotated during which it is still accepted, so parallel requests on a
    /// slow network do not log the user out. Reuse after this window revokes the whole login (theft detection).
    /// </summary>
    public int RefreshReuseGraceSeconds { get; init; } = 10;

    /// <summary>ECDSA P-256 private key (PKCS#8 PEM) for ES256. Required outside Development.</summary>
    public string SigningKeyPem { get; init; } = string.Empty;

    /// <summary>Key id ("kid") written into tokens, so keys can be rotated.</summary>
    public string KeyId { get; init; } = string.Empty;
}
