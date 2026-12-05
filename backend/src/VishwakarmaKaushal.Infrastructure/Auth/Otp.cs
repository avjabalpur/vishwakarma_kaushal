using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Domain.Users;

namespace VishwakarmaKaushal.Infrastructure.Auth;

/// <summary>Always returns the configured fixed code (010101). Blocked in Production by <see cref="AuthStartupGuard"/>.</summary>
public sealed class FixedOtpCodeGenerator(IOptions<OtpOptions> options) : IOtpCodeGenerator
{
    public string Generate() => options.Value.FixedCode;
}

/// <summary>Cryptographically random numeric code. Used once a real sender (SMS/WhatsApp) exists.</summary>
public sealed class RandomOtpCodeGenerator(IOptions<OtpOptions> options) : IOtpCodeGenerator
{
    public string Generate()
    {
        var length = options.Value.CodeLength;
        var max = (int)Math.Pow(10, length);
        return RandomNumberGenerator.GetInt32(0, max).ToString("D" + length.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture);
    }
}

/// <summary>Sends nothing (no SMS/WhatsApp vendor yet). Logs only a masked phone number, never the code.</summary>
public sealed partial class NoOpOtpSender(ILogger<NoOpOtpSender> logger) : IOtpSender
{
    public Task SendAsync(PhoneNumber phone, string code, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(phone);
        LogNotSent(logger, phone.Masked);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Login code created for {Phone}; not sent (no OTP sender configured).")]
    private static partial void LogNotSent(ILogger logger, string phone);
}

/// <summary>
/// HMAC-SHA256 of "phone:code" with a server-side key, so a database leak does not reveal live codes.
/// Without a configured key, Development uses a temporary one (pending codes stop working after a restart).
/// </summary>
public sealed class HmacOtpHasher : IOtpHasher
{
    private readonly byte[] _key;

    public HmacOtpHasher(IOptions<OtpOptions> options, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(environment);
        var configured = options.Value.HashKey;
        if (!string.IsNullOrWhiteSpace(configured))
        {
            _key = Convert.FromBase64String(configured);
        }
        else if (environment.IsDevelopment())
        {
            _key = RandomNumberGenerator.GetBytes(32);
        }
        else
        {
            throw new InvalidOperationException("Otp:HashKey must be configured outside Development.");
        }
    }

    public string Hash(PhoneNumber phone, string code) => Convert.ToBase64String(Compute(phone, code));

    public bool Matches(PhoneNumber phone, string code, string hash)
    {
        Span<byte> expected = stackalloc byte[32];
        return Convert.TryFromBase64String(hash, expected, out var written)
            && written == 32
            && CryptographicOperations.FixedTimeEquals(Compute(phone, code), expected);
    }

    private byte[] Compute(PhoneNumber phone, string code)
    {
        ArgumentNullException.ThrowIfNull(phone);
        return HMACSHA256.HashData(_key, Encoding.UTF8.GetBytes(phone.E164 + ":" + code));
    }
}
