using Microsoft.Extensions.Hosting;
using VishwakarmaKaushal.Application.Auth;

namespace VishwakarmaKaushal.Infrastructure.Auth;

/// <summary>
/// Refuses to start the API in Production with development-only authentication settings.
/// In particular the fixed OTP (010101) would let anyone sign in as any phone number, including admins.
/// </summary>
public static class AuthStartupGuard
{
    public static IReadOnlyList<string> FindProblems(OtpOptions otp, JwtSettings jwt, IHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(otp);
        ArgumentNullException.ThrowIfNull(jwt);
        ArgumentNullException.ThrowIfNull(environment);

        if (!environment.IsProduction())
        {
            return [];
        }

        var problems = new List<string>();
        if (otp.UsesFixedCode)
        {
            problems.Add("Otp:Generator is 'Fixed' (fixed code 010101). Configure a random generator and a real sender.");
        }

        if (string.Equals(otp.Sender, "None", StringComparison.OrdinalIgnoreCase))
        {
            problems.Add("Otp:Sender is 'None': users would never receive their login code.");
        }

        if (string.IsNullOrWhiteSpace(otp.HashKey))
        {
            problems.Add("Otp:HashKey is not configured.");
        }

        if (string.IsNullOrWhiteSpace(jwt.SigningKeyPem))
        {
            problems.Add("Auth:Jwt:SigningKeyPem is not configured.");
        }

        return problems;
    }

    public static void EnsureSafe(OtpOptions otp, JwtSettings jwt, IHostEnvironment environment)
    {
        var problems = FindProblems(otp, jwt, environment);
        if (problems.Count > 0)
        {
            throw new InvalidOperationException(
                "Unsafe authentication settings for Production:" + Environment.NewLine + string.Join(Environment.NewLine, problems));
        }
    }
}
