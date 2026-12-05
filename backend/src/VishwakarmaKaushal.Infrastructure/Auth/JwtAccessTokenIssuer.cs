using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Auth.Abstractions;

namespace VishwakarmaKaushal.Infrastructure.Auth;

/// <summary>Issues short-lived ES256 access tokens carrying user id, login family and security stamp.</summary>
public sealed class JwtAccessTokenIssuer(JwtSigningKeys keys, IOptions<JwtSettings> options) : IAccessTokenIssuer
{
    private static readonly JsonWebTokenHandler Handler = new() { SetDefaultTimesOnTokenCreation = false };

    public IssuedToken Issue(Guid userId, Guid sessionFamilyId, Guid securityStamp, DateTimeOffset now)
    {
        var settings = options.Value;
        var expires = now.AddMinutes(settings.AccessTokenMinutes);

        var token = Handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = settings.Issuer,
            Audience = settings.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expires.UtcDateTime,
            SigningCredentials = keys.SigningCredentials,
            Claims = new Dictionary<string, object>
            {
                [AuthClaimTypes.UserId] = userId.ToString(),
                [AuthClaimTypes.SessionFamilyId] = sessionFamilyId.ToString(),
                [AuthClaimTypes.SecurityStamp] = securityStamp.ToString(),
                [JwtRegisteredClaimNames.Jti] = Guid.CreateVersion7(now).ToString(),
            },
        });

        return new IssuedToken(token, expires);
    }
}
