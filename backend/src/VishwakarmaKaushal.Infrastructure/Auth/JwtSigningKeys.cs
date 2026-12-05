using System.Security.Cryptography;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace VishwakarmaKaushal.Infrastructure.Auth;

/// <summary>
/// The ES256 key used to sign and validate access tokens.
/// Without a configured key, Development generates a temporary one at startup (access tokens then stop working after a
/// restart; clients simply refresh). Every other environment must configure Auth:Jwt:SigningKeyPem.
/// </summary>
public sealed partial class JwtSigningKeys : IDisposable
{
    private readonly ECDsa _ecdsa;

    public JwtSigningKeys(IOptions<JwtSettings> options, IHostEnvironment environment, ILogger<JwtSigningKeys> logger)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(environment);
        var settings = options.Value;
        _ecdsa = ECDsa.Create();

        string keyId;
        if (!string.IsNullOrWhiteSpace(settings.SigningKeyPem))
        {
            _ecdsa.ImportFromPem(settings.SigningKeyPem);
            keyId = string.IsNullOrWhiteSpace(settings.KeyId) ? "vk-1" : settings.KeyId;
        }
        else if (environment.IsDevelopment())
        {
            _ecdsa.GenerateKey(ECCurve.NamedCurves.nistP256);
            keyId = "dev-" + Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
            LogTemporaryKey(logger);
        }
        else
        {
            _ecdsa.Dispose();
            throw new InvalidOperationException("Auth:Jwt:SigningKeyPem must be configured outside Development.");
        }

        SecurityKey = new ECDsaSecurityKey(_ecdsa) { KeyId = keyId };
        SigningCredentials = new SigningCredentials(SecurityKey, SecurityAlgorithms.EcdsaSha256);
    }

    public SecurityKey SecurityKey { get; }

    public SigningCredentials SigningCredentials { get; }

    public void Dispose() => _ecdsa.Dispose();

    [LoggerMessage(Level = LogLevel.Warning,
        Message = "No JWT signing key configured: using a temporary Development key. Access tokens stop working after a restart.")]
    private static partial void LogTemporaryKey(ILogger logger);
}
