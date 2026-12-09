namespace VishwakarmaKaushal.Application.Bookings;

/// <summary>Booking dates are Indian calendar dates.</summary>
internal static class BookingTime
{
    private static readonly TimeSpan IndiaOffset = TimeSpan.FromHours(5.5);

    /// <summary>How far ahead a customer can book.</summary>
    public const int MaxDaysAhead = 60;

    public static DateOnly TodayInIndia(DateTimeOffset utcNow) => DateOnly.FromDateTime(utcNow.ToOffset(IndiaOffset).DateTime);

    /// <summary>A new 4-digit completion code.</summary>
    public static string NewCompletionCode() => System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 10_000).ToString("D4",
        System.Globalization.CultureInfo.InvariantCulture);
}
