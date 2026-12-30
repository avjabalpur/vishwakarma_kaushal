using Dapper;
using VishwakarmaKaushal.Application.Customers;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Customers;

public sealed class CustomerRepository(DbSession session) : ICustomerRepository
{
    public async Task<bool> IsLiveCityAsync(Guid regionId, CancellationToken ct) =>
        (await QueryAsync<bool>(
            "SELECT EXISTS (SELECT 1 FROM regions WHERE id = @Id AND kind = 'city' AND operating_status = 'live')",
            new { Id = regionId }, ct).ConfigureAwait(false))[0];

    public Task CompleteOnboardingAsync(Guid userId, string displayName, string locale, Guid? homeRegionId, string termsVersion,
        DateTimeOffset now, CancellationToken ct) =>
        // Consents are added once per policy version (saving again does not add duplicate rows).
        ExecuteAsync("""
            UPDATE users SET display_name = @Name, preferred_locale = @Locale, home_region_id = @RegionId,
                   onboarded_at = COALESCE(onboarded_at, @Now)
            WHERE id = @UserId;

            INSERT INTO consents (id, user_id, consent_type, policy_version, granted_at)
            SELECT v.id, @UserId, v.consent_type, @Version, @Now
            FROM (VALUES (@TermsId, 'terms'), (@PrivacyId, 'privacy')) AS v (id, consent_type)
            WHERE NOT EXISTS (
              SELECT 1 FROM consents c
              WHERE c.user_id = @UserId AND c.consent_type = v.consent_type AND c.policy_version = @Version AND c.withdrawn_at IS NULL);
            """, new
        {
            UserId = userId,
            Name = displayName,
            Locale = locale,
            RegionId = homeRegionId,
            Version = termsVersion,
            Now = now,
            TermsId = Guid.CreateVersion7(now),
            PrivacyId = Guid.CreateVersion7(now),
        }, ct);

    public Task SetHomeCityAsync(Guid userId, Guid regionId, CancellationToken ct) =>
        ExecuteAsync("UPDATE users SET home_region_id = @RegionId WHERE id = @UserId", new { UserId = userId, RegionId = regionId }, ct);

    public async Task<IReadOnlyList<WelcomeOffer>> GetWelcomeOffersAsync(Guid userId, DateTimeOffset now, CancellationToken ct) =>
        // Active, started, not ended, still within the days after sign-up, for every city or the customer's city, and not
        // yet used on as many bookings as the offer allows.
        (await QueryAsync<OfferRow>("""
            SELECT o.id AS Id, o.name_en AS NameEn, o.name_hi AS NameHi, o.discount_kind AS DiscountKind, o.percent_off AS PercentOff,
                   o.flat_off_paise AS FlatOffPaise, o.max_discount_paise AS MaxDiscountPaise, o.min_booking_paise AS MinBookingPaise,
                   o.first_bookings AS FirstBookings, cen.name AS CategoryNameEn, COALESCE(chi.name, cen.name) AS CategoryNameHi,
                   LEAST(o.ends_at, u.created_at + make_interval(days => o.valid_days_after_signup)) AS ValidUntil
            FROM offers o
            JOIN users u ON u.id = @UserId
            LEFT JOIN category_translations cen ON cen.category_id = o.category_id AND cen.locale = 'en'
            LEFT JOIN category_translations chi ON chi.category_id = o.category_id AND chi.locale = 'hi'
            WHERE o.is_active
              AND (o.starts_at IS NULL OR o.starts_at <= @Now)
              AND (o.ends_at IS NULL OR o.ends_at > @Now)
              AND (o.valid_days_after_signup IS NULL OR u.created_at + make_interval(days => o.valid_days_after_signup) > @Now)
              AND (o.region_id IS NULL OR o.region_id = u.home_region_id)
              AND (SELECT count(*) FROM bookings b
                   WHERE b.offer_id = o.id AND b.customer_id = u.id
                     AND b.status NOT IN ('cancelled', 'declined', 'expired')
                     AND NOT (b.status = 'completed' AND COALESCE(b.offer_discount_paise, 0) = 0)) < o.first_bookings
            ORDER BY o.created_at DESC
            """, new { UserId = userId, Now = now }, ct).ConfigureAwait(false)).Select(r => r.ToModel()).ToList();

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

    private sealed class OfferRow
    {
        public Guid Id { get; set; }
        public string NameEn { get; set; } = "";
        public string? NameHi { get; set; }
        public string DiscountKind { get; set; } = "";
        public int? PercentOff { get; set; }
        public long? FlatOffPaise { get; set; }
        public long? MaxDiscountPaise { get; set; }
        public long MinBookingPaise { get; set; }
        public int FirstBookings { get; set; }
        public string? CategoryNameEn { get; set; }
        public string? CategoryNameHi { get; set; }
        public DateTime? ValidUntil { get; set; }

        public WelcomeOffer ToModel() => new(Id, NameEn, NameHi, DiscountKind, PercentOff, FlatOffPaise, MaxDiscountPaise, MinBookingPaise,
            FirstBookings, CategoryNameEn, CategoryNameHi, DbTime.ToOffset(ValidUntil));
    }
}
