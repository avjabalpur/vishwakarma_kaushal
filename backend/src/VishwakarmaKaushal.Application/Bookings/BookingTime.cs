using VishwakarmaKaushal.Domain.Bookings;

namespace VishwakarmaKaushal.Application.Bookings;

/// <summary>Booking dates and slots are Indian dates and times.</summary>
internal static class BookingTime
{
    private static readonly TimeSpan IndiaOffset = TimeSpan.FromHours(5.5);

    /// <summary>How far ahead a customer can book.</summary>
    public const int MaxDaysAhead = 60;

    public static DateOnly TodayInIndia(DateTimeOffset utcNow) => DateOnly.FromDateTime(utcNow.ToOffset(IndiaOffset).DateTime);

    /// <summary>When the slot starts on that date.</summary>
    public static DateTimeOffset SlotStart(DateOnly date, string slot) =>
        new(date.ToDateTime(new TimeOnly(TimeSlots.StartHour(slot), 0)), IndiaOffset);

    /// <summary>When the slot ends on that date.</summary>
    public static DateTimeOffset SlotEnd(DateOnly date, string slot) => SlotStart(date, slot).AddHours(TimeSlots.Hours);

    /// <summary>
    /// When the professional must answer by: the response time after now, but no later than the start of the last
    /// slot the customer can still be served in.
    /// </summary>
    public static DateTimeOffset RespondBy(DateTimeOffset now, int responseHours, DateOnly date, string lastSlot)
    {
        var byHours = now.AddHours(responseHours);
        var slotStart = SlotStart(date, lastSlot);
        return (slotStart < byHours ? slotStart : byHours).ToUniversalTime(); // the database stores UTC
    }

    /// <summary>A new 4-digit completion code.</summary>
    public static string NewCompletionCode() => System.Security.Cryptography.RandomNumberGenerator.GetInt32(0, 10_000).ToString("D4",
        System.Globalization.CultureInfo.InvariantCulture);
}
