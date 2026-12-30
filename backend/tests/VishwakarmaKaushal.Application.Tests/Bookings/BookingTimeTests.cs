using VishwakarmaKaushal.Application.Bookings;

namespace VishwakarmaKaushal.Application.Tests.Bookings;

public sealed class BookingTimeTests
{
    private static readonly DateOnly Day = new(2026, 12, 31);

    private static DateTimeOffset Utc(int day, int hour, int minute = 0) => new(2026, 12, day, hour, minute, 0, TimeSpan.Zero);

    [Fact]
    public void The_day_changes_at_midnight_in_india()
    {
        Assert.Equal(Day.AddDays(-1), BookingTime.TodayInIndia(Utc(30, 18, 29)));
        Assert.Equal(Day, BookingTime.TodayInIndia(Utc(30, 18, 30)));
    }

    [Fact]
    public void A_slot_is_two_indian_hours()
    {
        Assert.Equal(Utc(31, 4, 30), BookingTime.SlotStart(Day, "10-12"));
        Assert.Equal(Utc(31, 6, 30), BookingTime.SlotEnd(Day, "10-12"));
    }

    [Fact]
    public void The_answer_is_due_after_the_response_time_or_when_the_last_slot_starts()
    {
        Assert.Equal(Utc(29, 12), BookingTime.RespondBy(Utc(28, 12), 24, Day, "10-12"));
        Assert.Equal(Utc(31, 4, 30), BookingTime.RespondBy(Utc(30, 12), 24, Day, "10-12"));
    }

    [Fact]
    public void Completion_codes_have_four_digits() =>
        Assert.All(Enumerable.Range(0, 200).Select(_ => BookingTime.NewCompletionCode()), c => Assert.Matches("^[0-9]{4}$", c));

    [Fact]
    public void Each_slot_of_a_day_is_past_busy_or_available()
    {
        SlotLoad[] loads = [new(Day, "12-14", 1), new(Day, "14-16", 2), new(Day.AddDays(1), "16-18", 9)];

        // 10:00 in India: the 10-12 slot has just started
        var states = SlotStates.ForDay(Day, capacity: 2, loads, blocked: false, Utc(31, 4, 30)).Select(s => s.State);

        Assert.Equal(["past", "past", "available", "busy", "available", "available"], states);
    }

    [Fact]
    public void A_day_off_blocks_every_slot_that_is_left() => Assert.Equal(["past", "blocked", "blocked", "blocked", "blocked", "blocked"],
        SlotStates.ForDay(Day, 1, [], blocked: true, Utc(31, 2, 30)).Select(s => s.State));
}
