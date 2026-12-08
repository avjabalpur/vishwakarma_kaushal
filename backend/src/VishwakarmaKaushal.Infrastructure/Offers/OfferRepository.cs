using Dapper;
using VishwakarmaKaushal.Application.Offers;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Offers;

public sealed class OfferRepository(DbSession session) : IOfferRepository
{
    private const string Select = """
        SELECT o.id AS Id, o.name_en AS NameEn, o.name_hi AS NameHi, o.discount_kind AS DiscountKind, o.percent_off AS PercentOff,
               o.flat_off_paise AS FlatOffPaise, o.max_discount_paise AS MaxDiscountPaise, o.min_booking_paise AS MinBookingPaise,
               o.first_bookings AS FirstBookings, o.valid_days_after_signup AS ValidDaysAfterSignup,
               o.category_id AS CategoryId, cen.name AS CategoryNameEn, COALESCE(chi.name, cen.name) AS CategoryNameHi,
               o.region_id AS RegionId, ren.name AS RegionNameEn, COALESCE(rhi.name, ren.name) AS RegionNameHi,
               o.starts_at AS StartsAt, o.ends_at AS EndsAt, o.is_active AS IsActive, o.updated_at AS UpdatedAt,
               COALESCE(u.display_name, u.phone_e164) AS UpdatedByName
        FROM offers o
        LEFT JOIN category_translations cen ON cen.category_id = o.category_id AND cen.locale = 'en'
        LEFT JOIN category_translations chi ON chi.category_id = o.category_id AND chi.locale = 'hi'
        LEFT JOIN region_translations ren ON ren.region_id = o.region_id AND ren.locale = 'en'
        LEFT JOIN region_translations rhi ON rhi.region_id = o.region_id AND rhi.locale = 'hi'
        LEFT JOIN users u ON u.id = o.updated_by
        """;

    private const string Columns = """
        name_en = @NameEn, name_hi = @NameHi, discount_kind = @DiscountKind, percent_off = @PercentOff, flat_off_paise = @FlatOffPaise,
        max_discount_paise = @MaxDiscountPaise, min_booking_paise = @MinBookingPaise, first_bookings = @FirstBookings,
        valid_days_after_signup = @ValidDaysAfterSignup, category_id = @CategoryId, region_id = @RegionId,
        starts_at = @StartsAt, ends_at = @EndsAt, is_active = @IsActive, updated_by = @AdminId
        """;

    public async Task<IReadOnlyList<AdminOffer>> ListAsync(CancellationToken ct) =>
        (await QueryAsync<Row>(Select + " ORDER BY o.created_at DESC", new { }, ct).ConfigureAwait(false)).Select(r => r.ToModel()).ToList();

    public async Task<AdminOffer?> GetAsync(Guid id, CancellationToken ct) =>
        (await QueryAsync<Row>(Select + " WHERE o.id = @Id", new { Id = id }, ct).ConfigureAwait(false)).Select(r => r.ToModel()).FirstOrDefault();

    public async Task<bool> CategoryExistsAsync(Guid id, CancellationToken ct) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM categories WHERE id = @Id AND is_active)", new { Id = id }, ct).ConfigureAwait(false))[0];

    public async Task<bool> CityExistsAsync(Guid id, CancellationToken ct) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM regions WHERE id = @Id AND kind = 'city')", new { Id = id }, ct).ConfigureAwait(false))[0];

    public Task CreateAsync(Guid id, OfferInput input, Guid adminId, CancellationToken ct) =>
        ExecuteAsync("""
            INSERT INTO offers (id, name_en, name_hi, discount_kind, percent_off, flat_off_paise, max_discount_paise, min_booking_paise,
                                first_bookings, valid_days_after_signup, category_id, region_id, starts_at, ends_at, is_active,
                                created_by, updated_by)
            VALUES (@Id, @NameEn, @NameHi, @DiscountKind, @PercentOff, @FlatOffPaise, @MaxDiscountPaise, @MinBookingPaise,
                    @FirstBookings, @ValidDaysAfterSignup, @CategoryId, @RegionId, @StartsAt, @EndsAt, @IsActive, @AdminId, @AdminId)
            """, Parameters(id, input, adminId), ct);

    public Task UpdateAsync(Guid id, OfferInput input, Guid adminId, CancellationToken ct) =>
        ExecuteAsync("UPDATE offers SET " + Columns + " WHERE id = @Id", Parameters(id, input, adminId), ct);

    private static object Parameters(Guid id, OfferInput input, Guid adminId)
    {
        ArgumentNullException.ThrowIfNull(input);
        return new
        {
            Id = id,
            input.NameEn,
            input.NameHi,
            input.DiscountKind,
            input.PercentOff,
            input.FlatOffPaise,
            input.MaxDiscountPaise,
            MinBookingPaise = input.MinBookingPaise ?? 0,
            FirstBookings = input.FirstBookings ?? 1,
            input.ValidDaysAfterSignup,
            input.CategoryId,
            input.RegionId,
            StartsAt = input.StartsAt?.ToUniversalTime(),
            EndsAt = input.EndsAt?.ToUniversalTime(),
            IsActive = input.IsActive ?? false,
            AdminId = adminId,
        };
    }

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

    private sealed class Row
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
        public int? ValidDaysAfterSignup { get; set; }
        public Guid? CategoryId { get; set; }
        public string? CategoryNameEn { get; set; }
        public string? CategoryNameHi { get; set; }
        public Guid? RegionId { get; set; }
        public string? RegionNameEn { get; set; }
        public string? RegionNameHi { get; set; }
        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }
        public bool IsActive { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? UpdatedByName { get; set; }

        public AdminOffer ToModel() => new(Id, NameEn, NameHi, DiscountKind, PercentOff, FlatOffPaise, MaxDiscountPaise, MinBookingPaise,
            FirstBookings, ValidDaysAfterSignup, CategoryId, CategoryNameEn, CategoryNameHi, RegionId, RegionNameEn, RegionNameHi,
            DbTime.ToOffset(StartsAt), DbTime.ToOffset(EndsAt), IsActive, DbTime.ToOffset(UpdatedAt), UpdatedByName);
    }
}
