using Dapper;
using VishwakarmaKaushal.Application.Bookings;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Bookings;

public sealed class BookingScheduleRepository(DbSession session) : IBookingScheduleRepository
{
    public async Task<int?> GetApprovedCapacityAsync(Guid providerId, CancellationToken ct) =>
        (await QueryAsync<int?>("""
            SELECT p.slot_capacity::int FROM providers p
            JOIN users u ON u.id = p.user_id AND u.status = 'active'
            WHERE p.id = @Id AND p.status = 'approved' AND p.deleted_at IS NULL
            """, new { Id = providerId }, ct).ConfigureAwait(false)).FirstOrDefault();

    public async Task<int> LockCapacityAsync(Guid providerId, CancellationToken ct) =>
        (await QueryAsync<int>("SELECT slot_capacity::int FROM providers WHERE id = @Id FOR UPDATE", new { Id = providerId }, ct)
            .ConfigureAwait(false)).FirstOrDefault(1);

    public async Task<int> GetCapacityAsync(Guid providerId, CancellationToken ct) =>
        (await QueryAsync<int>("SELECT slot_capacity::int FROM providers WHERE id = @Id", new { Id = providerId }, ct)
            .ConfigureAwait(false)).FirstOrDefault(1);

    public Task SetCapacityAsync(Guid providerId, int capacity, CancellationToken ct) =>
        ExecuteAsync("""
            UPDATE providers SET slot_capacity = @Capacity, version = version + 1 WHERE id = @Id AND slot_capacity <> @Capacity
            """, new { Id = providerId, Capacity = capacity }, ct);

    public async Task<IReadOnlyList<SlotLoad>> GetSlotLoadAsync(Guid providerId, DateOnly from, DateOnly to, Guid? exceptBookingId,
        CancellationToken ct) =>
        (await QueryAsync<LoadRow>("""
            SELECT scheduled_date AS Date, time_slot AS Slot, count(*)::int AS Count
            FROM bookings
            WHERE provider_id = @Id AND status IN ('confirmed', 'in_progress')
              AND scheduled_date BETWEEN @From::date AND @To::date AND time_slot IS NOT NULL
              AND (@Except::uuid IS NULL OR id <> @Except::uuid)
            GROUP BY scheduled_date, time_slot
            """, new { Id = providerId, From = ToDb(from), To = ToDb(to), Except = exceptBookingId }, ct).ConfigureAwait(false))
        .Select(r => new SlotLoad(DateOnly.FromDateTime(r.Date), r.Slot, r.Count)).ToList();

    public async Task<IReadOnlyList<BlockedDate>> GetBlockedDatesAsync(Guid providerId, DateOnly from, DateOnly to, CancellationToken ct) =>
        (await QueryAsync<BlockedRow>("""
            SELECT blocked_date AS Date, note AS Note FROM provider_blocked_dates
            WHERE provider_id = @Id AND blocked_date BETWEEN @From::date AND @To::date
            ORDER BY blocked_date
            """, new { Id = providerId, From = ToDb(from), To = ToDb(to) }, ct).ConfigureAwait(false))
        .Select(r => new BlockedDate(DateOnly.FromDateTime(r.Date), r.Note)).ToList();

    public Task BlockDateAsync(Guid providerId, DateOnly date, string? note, DateTimeOffset now, CancellationToken ct) =>
        ExecuteAsync("""
            INSERT INTO provider_blocked_dates (provider_id, blocked_date, note, created_at) VALUES (@Id, @Date::date, @Note, @Now)
            ON CONFLICT (provider_id, blocked_date) DO UPDATE SET note = EXCLUDED.note
            """, new { Id = providerId, Date = ToDb(date), Note = note, Now = now }, ct);

    public Task UnblockDateAsync(Guid providerId, DateOnly date, CancellationToken ct) =>
        ExecuteAsync("DELETE FROM provider_blocked_dates WHERE provider_id = @Id AND blocked_date = @Date::date",
            new { Id = providerId, Date = ToDb(date) }, ct);

    public async Task<int> CountOngoingJobsAsync(Guid providerId, DateOnly date, Guid exceptBookingId, CancellationToken ct) =>
        // Jobs that started (or are booked) on or before the date and are expected to run past it. A job without a
        // finish date only counts on its own day, which the slot check already covers, so it is left out here.
        (await QueryAsync<int>("""
            SELECT count(*)::int FROM bookings
            WHERE provider_id = @Id AND id <> @Except AND status IN ('confirmed', 'in_progress')
              AND scheduled_date <= @Date::date AND expected_finish_date >= @Date::date
            """, new { Id = providerId, Except = exceptBookingId, Date = ToDb(date) }, ct).ConfigureAwait(false))[0];

    private static DateTime ToDb(DateOnly date) => date.ToDateTime(TimeOnly.MinValue);

    private async Task<List<T>> QueryAsync<T>(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return (await connection.QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct))
            .ConfigureAwait(false)).AsList();
    }

    private async Task ExecuteAsync(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct)).ConfigureAwait(false);
    }

    private sealed class LoadRow
    {
        public DateTime Date { get; set; }
        public string Slot { get; set; } = "";
        public int Count { get; set; }
    }

    private sealed class BlockedRow
    {
        public DateTime Date { get; set; }
        public string? Note { get; set; }
    }
}
