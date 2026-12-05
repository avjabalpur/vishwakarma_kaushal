namespace VishwakarmaKaushal.Application.Auth;

/// <summary>Settings from the "Otp" configuration section.</summary>
public sealed class OtpOptions
{
    public const string SectionName = "Otp";

    /// <summary>"Fixed" (always <see cref="FixedCode"/>; never allowed in Production) or "Random".</summary>
    public string Generator { get; init; } = "Fixed";

    public string FixedCode { get; init; } = "010101";

    /// <summary>"None" until an SMS/WhatsApp vendor is chosen.</summary>
    public string Sender { get; init; } = "None";

    public int CodeLength { get; init; } = 6;

    public int CodeLifetimeSeconds { get; init; } = 300;

    public int ResendCooldownSeconds { get; init; } = 30;

    public int MaxRequestsPerHour { get; init; } = 5;

    /// <summary>Base64 key for hashing OTPs (HMAC-SHA256). Generated at startup in Development when empty.</summary>
    public string HashKey { get; init; } = string.Empty;

    public bool UsesFixedCode => string.Equals(Generator, "Fixed", StringComparison.OrdinalIgnoreCase);
}
