using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Providers;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Domain.Bookings;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Bookings;

/// <summary>
/// One slot of a day for one professional. State: available; busy (full with confirmed jobs); blocked (the
/// professional is away that day); past (the slot has started).
/// </summary>
public sealed record SlotAvailability(string Slot, string State);

public sealed record DayAvailability(DateOnly Date, IReadOnlyList<SlotAvailability> Slots);

/// <summary>A day the professional takes no new bookings (leave, festival). Note: private to the professional.</summary>
public sealed record BlockedDate(DateOnly Date, string? Note);

/// <summary>The professional's own schedule settings: jobs per slot and the days they are away (today onwards).</summary>
public sealed record ProviderScheduleSettings(int SlotCapacity, IReadOnlyList<BlockedDate> BlockedDates);

/// <summary>Confirmed or in-progress jobs of a professional in one slot.</summary>
public sealed record SlotLoad(DateOnly Date, string Slot, int Count);

public static class SlotStates
{
    public const string Available = "available";
    public const string Busy = "busy";
    public const string Blocked = "blocked";
    public const string Past = "past";

    /// <summary>The state of every slot on one day.</summary>
    public static IReadOnlyList<SlotAvailability> ForDay(DateOnly date, int capacity, IEnumerable<SlotLoad> loads, bool blocked,
        DateTimeOffset now) =>
        TimeSlots.Ordered.Select(slot =>
        {
            var state = BookingTime.SlotStart(date, slot) <= now ? Past
                : blocked ? Blocked
                : loads.Where(l => l.Date == date && l.Slot == slot).Sum(l => l.Count) >= capacity ? Busy
                : Available;
            return new SlotAvailability(slot, state);
        }).ToList();
}

public static class ScheduleErrors
{
    public static readonly Error ProviderNotBookable = Error.NotFound(
        "schedule.provider_not_bookable", "This professional is not taking bookings.");

    public static readonly Error InvalidRange = Error.Validation(
        "schedule.invalid_range", "Choose a start date from today up to 60 days ahead and up to 14 days.");

    public static readonly Error InvalidCapacity = Error.Validation(
        "schedule.invalid_capacity", "Choose from 1 to 10 jobs per time slot.");

    public static readonly Error InvalidBlockedDate = Error.Validation(
        "schedule.invalid_blocked_date", "Choose a date from today up to 60 days ahead; keep the note under 200 characters.");

    public static readonly Error TooManyBlockedDates = Error.Validation(
        "schedule.too_many_blocked_dates", "You can block up to 60 upcoming days.");
}

public interface IBookingScheduleRepository
{
    /// <summary>
    /// Jobs per slot of an approved professional with an active account; null otherwise. A paused professional still
    /// has a calendar (to move their accepted bookings); booking checks that they take new work.
    /// </summary>
    Task<int?> GetApprovedCapacityAsync(Guid providerId, CancellationToken ct);

    /// <summary>
    /// Locks the professional's row until the transaction ends, so two bookings cannot fill the same last place, and
    /// returns their jobs per slot.
    /// </summary>
    Task<int> LockCapacityAsync(Guid providerId, CancellationToken ct);

    Task<int> GetCapacityAsync(Guid providerId, CancellationToken ct);

    Task SetCapacityAsync(Guid providerId, int capacity, CancellationToken ct);

    /// <summary>Confirmed and in-progress jobs per slot between the dates (inclusive), leaving out one booking if given.</summary>
    Task<IReadOnlyList<SlotLoad>> GetSlotLoadAsync(Guid providerId, DateOnly from, DateOnly to, Guid? exceptBookingId, CancellationToken ct);

    Task<IReadOnlyList<BlockedDate>> GetBlockedDatesAsync(Guid providerId, DateOnly from, DateOnly to, CancellationToken ct);

    /// <summary>Adds the day, or updates its note when it is already blocked.</summary>
    Task BlockDateAsync(Guid providerId, DateOnly date, string? note, DateTimeOffset now, CancellationToken ct);

    Task UnblockDateAsync(Guid providerId, DateOnly date, CancellationToken ct);

    /// <summary>
    /// The professional's other confirmed or in-progress jobs running on the date (started on or before it and not
    /// expected to finish before it).
    /// </summary>
    Task<int> CountOngoingJobsAsync(Guid providerId, DateOnly date, Guid exceptBookingId, CancellationToken ct);
}

/// <summary>
/// When a professional can be booked: free, busy, blocked and past slots for customers, and the professional's own
/// settings (jobs per slot, days away).
/// </summary>
public sealed class BookingSchedule(
    IBookingScheduleRepository schedule,
    IProviderRepository providers,
    ICurrentUser currentUser,
    IClock clock)
{
    public const int MaxDays = 14;

    /// <summary>Each slot's state for an approved professional, from a date (default today) for up to 14 days.</summary>
    public async Task<Result<IReadOnlyList<DayAvailability>>> GetAvailabilityAsync(Guid providerId, DateOnly? from, int? days,
        CancellationToken ct)
    {
        var now = clock.UtcNow;
        var today = BookingTime.TodayInIndia(now);
        var start = from ?? today;
        var count = days ?? 7;
        if (start < today || start > today.AddDays(BookingTime.MaxDaysAhead) || count is < 1 or > MaxDays) return ScheduleErrors.InvalidRange;

        var end = start.AddDays(count - 1);
        var lastBookable = today.AddDays(BookingTime.MaxDaysAhead);
        if (end > lastBookable) end = lastBookable;

        var capacity = await schedule.GetApprovedCapacityAsync(providerId, ct).ConfigureAwait(false);
        if (capacity is null) return ScheduleErrors.ProviderNotBookable;

        var loads = await schedule.GetSlotLoadAsync(providerId, start, end, null, ct).ConfigureAwait(false);
        var blocked = (await schedule.GetBlockedDatesAsync(providerId, start, end, ct).ConfigureAwait(false)).Select(b => b.Date).ToHashSet();

        var result = new List<DayAvailability>();
        for (var date = start; date <= end; date = date.AddDays(1))
        {
            result.Add(new DayAvailability(date, SlotStates.ForDay(date, capacity.Value, loads, blocked.Contains(date), now)));
        }

        return result;
    }

    public async Task<Result<ProviderScheduleSettings>> GetOwnAsync(CancellationToken ct)
    {
        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        var today = BookingTime.TodayInIndia(clock.UtcNow);
        var capacity = await schedule.GetCapacityAsync(providerId.Value, ct).ConfigureAwait(false);
        var blocked = await schedule.GetBlockedDatesAsync(providerId.Value, today, today.AddDays(BookingTime.MaxDaysAhead), ct).ConfigureAwait(false);
        return new ProviderScheduleSettings(capacity, blocked);
    }

    /// <summary>How many confirmed jobs the professional takes in one slot (1 to 10).</summary>
    public async Task<Result> SetCapacityAsync(int capacity, CancellationToken ct)
    {
        if (capacity is < 1 or > SlotCapacity.Max) return ScheduleErrors.InvalidCapacity;
        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        await schedule.SetCapacityAsync(providerId.Value, capacity, ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Blocks a day: customers cannot request it. Bookings already made for that day stay; the professional answers
    /// or moves them.
    /// </summary>
    public async Task<Result> BlockDateAsync(DateOnly date, string? note, CancellationToken ct)
    {
        var clean = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        var today = BookingTime.TodayInIndia(clock.UtcNow);
        if (date < today || date > today.AddDays(BookingTime.MaxDaysAhead) || clean is { Length: > 200 }) return ScheduleErrors.InvalidBlockedDate;

        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        var upcoming = await schedule.GetBlockedDatesAsync(providerId.Value, today, today.AddDays(BookingTime.MaxDaysAhead), ct).ConfigureAwait(false);
        if (upcoming.Count >= BookingTime.MaxDaysAhead && upcoming.All(b => b.Date != date)) return ScheduleErrors.TooManyBlockedDates;

        await schedule.BlockDateAsync(providerId.Value, date, clean, clock.UtcNow, ct).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> UnblockDateAsync(DateOnly date, CancellationToken ct)
    {
        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        await schedule.UnblockDateAsync(providerId.Value, date, ct).ConfigureAwait(false);
        return Result.Success();
    }
}
