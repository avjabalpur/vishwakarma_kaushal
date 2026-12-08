using System.Security.Cryptography;

namespace VishwakarmaKaushal.Application.Common;

/// <summary>
/// 6-character codes people type from print or read out (QR codes, referral codes): letters and digits that are not
/// easily confused (no 0/O, 1/I/L). 31^6 ≈ 887 million codes.
/// </summary>
public static class ShortCodes
{
    public const string Alphabet = "ABCDEFGHJKMNPQRSTUVWXYZ23456789";

    public const int Length = 6;

    public static string New() => RandomNumberGenerator.GetString(Alphabet, Length);

    /// <summary>Trimmed and upper-cased; null when it cannot be a code.</summary>
    public static string? Normalize(string? code)
    {
        var normalized = code?.Trim().ToUpperInvariant();
        return normalized is { Length: Length } && normalized.All(c => Alphabet.Contains(c, StringComparison.Ordinal)) ? normalized : null;
    }
}
