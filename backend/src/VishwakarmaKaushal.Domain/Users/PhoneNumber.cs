using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Domain.Users;

/// <summary>
/// An Indian mobile number, always stored as E.164 (+91 followed by 10 digits starting with 6-9).
/// Accepts the ways people actually type it: "98765 43210", "+91 98765-43210", "09876543210", "919876543210".
/// </summary>
public sealed record PhoneNumber
{
    private PhoneNumber(string e164) => E164 = e164;

    public string E164 { get; }

    /// <summary>Masked for logs and messages, e.g. "+91 98******10".</summary>
    public string Masked => $"+91 {E164[3..5]}******{E164[^2..]}";

    public static Result<PhoneNumber> Parse(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return PhoneErrors.Required;
        }

        Span<char> digits = stackalloc char[input.Length];
        var count = 0;
        foreach (var c in input)
        {
            if (char.IsAsciiDigit(c))
            {
                digits[count++] = c;
            }
            else if (c is not (' ' or '-' or '(' or ')' or '+' or '.'))
            {
                return PhoneErrors.Invalid;
            }
        }

        ReadOnlySpan<char> national = count switch
        {
            10 => digits[..10],
            11 when digits[0] == '0' => digits[1..11],
            12 when digits[0] == '9' && digits[1] == '1' => digits[2..12],
            _ => [],
        };

        if (national.Length != 10 || national[0] is < '6' or > '9')
        {
            return PhoneErrors.Invalid;
        }

        return new PhoneNumber("+91" + new string(national));
    }

    /// <summary>Rebuilds a value that is already stored in E.164 form (e.g. read from the database).</summary>
    public static PhoneNumber FromE164(string e164) =>
        Parse(e164) is { IsSuccess: true } result ? result.Value : throw new ArgumentException("Not a valid stored phone number.", nameof(e164));

    public override string ToString() => Masked;
}

public static class PhoneErrors
{
    public static readonly Error Required = Error.Validation("phone.required", "Enter your mobile number.");

    public static readonly Error Invalid = Error.Validation("phone.invalid", "Enter a valid 10-digit Indian mobile number.");
}
