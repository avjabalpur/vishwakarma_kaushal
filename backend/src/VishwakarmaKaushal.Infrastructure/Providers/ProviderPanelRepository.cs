using Dapper;
using VishwakarmaKaushal.Application.Providers;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Providers;

public sealed class ProviderPanelRepository(DbSession session) : IProviderPanelRepository
{
    public async Task<ProviderWorkCounts> GetWorkCountsAsync(Guid providerId, Guid userId, DateTimeOffset now, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        // New leads: live requests sent to this provider, or open requests for one of their services within their
        // travel distance, that they have not quoted yet (never their own requests).
        var row = await connection.QuerySingleAsync<CountsRow>(new CommandDefinition("""
            SELECT
              (SELECT count(*)::int FROM provider_services WHERE provider_id = @P AND is_active) AS ActiveServices,
              (SELECT count(*)::int
                 FROM service_requests r JOIN providers p ON p.id = @P
                WHERE r.status IN ('open', 'quoted') AND r.expires_at > @Now AND r.customer_id <> p.user_id
                  AND (r.target_provider_id = @P
                       OR (r.target_provider_id IS NULL
                           AND r.category_id IN (SELECT category_id FROM provider_services WHERE provider_id = @P AND is_active)
                           AND p.base_location IS NOT NULL
                           AND ST_DWithin(r.location, p.base_location, p.service_radius_km * 1000)))
                  AND NOT EXISTS (SELECT 1 FROM quotations q WHERE q.request_id = r.id AND q.provider_id = @P)) AS NewLeads,
              (SELECT count(*)::int FROM quotations WHERE provider_id = @P AND status = 'submitted') AS OpenQuotes,
              (SELECT count(*)::int FROM bookings
                WHERE provider_id = @P AND status IN ('requested', 'confirmed', 'in_progress')) AS UpcomingBookings,
              (SELECT count(*)::int FROM notifications WHERE user_id = @U AND read_at IS NULL) AS UnreadNotifications
            """, new { P = providerId, U = userId, Now = now }, session.Transaction, cancellationToken: ct)).ConfigureAwait(false);
        return new ProviderWorkCounts(row.ActiveServices, row.NewLeads, row.OpenQuotes, row.UpcomingBookings, row.UnreadNotifications);
    }

    public async Task SetAvailabilityAsync(Guid providerId, bool isAvailable, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(
            "UPDATE providers SET is_available = @Available, version = version + 1 WHERE id = @Id AND is_available <> @Available",
            new { Id = providerId, Available = isAvailable }, session.Transaction, cancellationToken: ct)).ConfigureAwait(false);
    }

    private sealed class CountsRow
    {
        public int ActiveServices { get; set; }
        public int NewLeads { get; set; }
        public int OpenQuotes { get; set; }
        public int UpcomingBookings { get; set; }
        public int UnreadNotifications { get; set; }
    }
}
