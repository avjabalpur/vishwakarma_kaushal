using Dapper;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Providers;
using VishwakarmaKaushal.Infrastructure.Catalog;
using VishwakarmaKaushal.Infrastructure.Common;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Providers;

public sealed class ProviderSearchRepository(DbSession session) : IProviderSearchRepository
{
    /// <summary>Services that match the search: the service itself, or the trade's services; active, with an active trade.</summary>
    private const string MatchingService = """
        s.is_active AND (s.id = @CategoryId OR s.parent_id = @CategoryId)
        AND NOT EXISTS (SELECT 1 FROM categories t WHERE t.id = s.parent_id AND NOT t.is_active)
        """;

    public async Task<(bool CityLive, bool ServiceOffered)> GetAvailabilityAsync(Guid categoryId, Guid cityId, CancellationToken ct)
    {
        var row = (await QueryAsync<AvailabilityRow>($"""
            SELECT r.id IS NOT NULL AS CityLive,
                   EXISTS (SELECT 1 FROM categories s WHERE {MatchingService} AND {CatalogSql.ServiceOfferedIn("s", "r")}) AS ServiceOffered
            FROM (SELECT 1) one
            LEFT JOIN regions r ON r.id = @CityId AND r.kind = 'city' AND r.operating_status = 'live' AND r.center IS NOT NULL
            """, new { CategoryId = categoryId, CityId = cityId }, ct).ConfigureAwait(false))[0];
        return (row.CityLive, row.CityLive && row.ServiceOffered);
    }

    private static readonly Dictionary<string, string> SortColumns = new()
    {
        ["rating"] = "p.rating_avg",
        ["price"] = "m.price_min_paise",
        ["distance"] = "ST_Distance(p.base_location, r.center)",
        ["experience"] = "p.experience_years",
        ["jobs"] = "p.completed_jobs_count",
    };

    public async Task<(int Total, IReadOnlyList<ProviderSearchItem> Items)> SearchAsync(Guid categoryId, Guid cityId, ListQuery list, int offset,
        int limit, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(list);
        var order = SqlSort.OrderBy(list.Sort, SortColumns, """
            (p.pm_vishwakarma_verified_at IS NOT NULL) DESC, p.rating_avg DESC, p.rating_count DESC,
                     ST_Distance(p.base_location, r.center), p.id
            """, "p.rating_count DESC, p.id");
        // The spatial index narrows candidates to 100 km (the largest travel distance); each professional's own
        // distance then decides. Phone numbers and addresses are never selected here.
        var rows = await QueryAsync<SearchRow>($"""
            WITH r AS (
              SELECT id, center, service_scope FROM regions
              WHERE id = @CityId AND kind = 'city' AND operating_status = 'live' AND center IS NOT NULL)
            SELECT p.id AS Id, u.display_name AS DisplayName, p.business_name AS BusinessName, p.profile_photo_file_id AS PhotoId,
                   p.experience_years AS ExperienceYears, p.rating_avg AS RatingAvg, p.rating_count AS RatingCount,
                   p.completed_jobs_count AS CompletedJobsCount,
                   ST_Distance(p.base_location, r.center) / 1000.0 AS DistanceKm,
                   p.pm_vishwakarma_verified_at IS NOT NULL AS PmVishwakarma,
                   p.account_type AS AccountType, p.team_size_band AS TeamSizeBand,
                   m.service_id AS ServiceId, m.name_en AS ServiceNameEn, m.name_hi AS ServiceNameHi,
                   m.pricing_type AS PricingType, m.price_min_paise AS PriceMinPaise, m.price_max_paise AS PriceMaxPaise,
                   m.unit AS Unit, p.visit_fee_waived_above_paise AS VisitFeeWaivedAbovePaise, p.visit_fee_paise AS VisitFeePaise,
                   m.provider_service_id AS ProviderServiceId,
                   count(*) OVER () AS Total
            FROM r
            JOIN providers p ON ST_DWithin(p.base_location, r.center, 100000)
                            AND ST_DWithin(p.base_location, r.center, p.service_radius_km * 1000)
            JOIN users u ON u.id = p.user_id AND u.status = 'active'
            CROSS JOIN LATERAL (
              SELECT ps.id AS provider_service_id, s.id AS service_id, COALESCE(en.name, s.slug) AS name_en, COALESCE(hi.name, en.name, s.slug) AS name_hi,
                     ps.pricing_type, ps.price_min_paise, ps.price_max_paise, ps.unit
              FROM provider_services ps
              JOIN categories s ON s.id = ps.category_id
              LEFT JOIN category_translations en ON en.category_id = s.id AND en.locale = 'en'
              LEFT JOIN category_translations hi ON hi.category_id = s.id AND hi.locale = 'hi'
              WHERE ps.provider_id = p.id AND ps.is_active AND {MatchingService} AND {CatalogSql.ServiceOfferedIn("s", "r")}
              ORDER BY ps.price_min_paise NULLS LAST, s.sort_order
              LIMIT 1) m
            WHERE p.status = 'approved' AND p.is_available AND p.deleted_at IS NULL AND p.commission_blocked_at IS NULL
              AND (@Search::text IS NULL OR u.display_name ILIKE @Search OR p.business_name ILIKE @Search)
            ORDER BY {order}
            OFFSET @Offset LIMIT @Limit
            """, new { CategoryId = categoryId, CityId = cityId, Search = SqlSort.Contains(list.Search), Offset = offset, Limit = limit }, ct)
            .ConfigureAwait(false);

        return (rows.Count == 0 ? 0 : (int)rows[0].Total, rows.Select(r => r.ToModel()).ToList());
    }

    public async Task<IReadOnlyList<FeaturedProvider>> GetFeaturedAsync(int limit, CancellationToken ct) =>
        (await QueryAsync<FeaturedRow>($"""
            SELECT p.id AS Id, u.display_name AS DisplayName, p.business_name AS BusinessName, p.profile_photo_file_id AS PhotoId,
                   p.experience_years AS ExperienceYears, p.rating_avg AS RatingAvg, p.rating_count AS RatingCount,
                   p.completed_jobs_count AS CompletedJobsCount, 0::float8 AS DistanceKm,
                   p.pm_vishwakarma_verified_at IS NOT NULL AS PmVishwakarma,
                   p.account_type AS AccountType, p.team_size_band AS TeamSizeBand,
                   m.service_id AS ServiceId, m.name_en AS ServiceNameEn, m.name_hi AS ServiceNameHi,
                   m.pricing_type AS PricingType, m.price_min_paise AS PriceMinPaise, m.price_max_paise AS PriceMaxPaise,
                   m.unit AS Unit, p.visit_fee_waived_above_paise AS VisitFeeWaivedAbovePaise, p.visit_fee_paise AS VisitFeePaise,
                   m.provider_service_id AS ProviderServiceId,
                   COALESCE(ren.name, r.slug) AS CityNameEn, COALESCE(rhi.name, ren.name, r.slug) AS CityNameHi
            FROM providers p
            JOIN users u ON u.id = p.user_id AND u.status = 'active'
            JOIN regions r ON r.id = p.base_region_id AND r.kind = 'city' AND r.operating_status = 'live'
            LEFT JOIN region_translations ren ON ren.region_id = r.id AND ren.locale = 'en'
            LEFT JOIN region_translations rhi ON rhi.region_id = r.id AND rhi.locale = 'hi'
            CROSS JOIN LATERAL (
              SELECT ps.id AS provider_service_id, s.id AS service_id, COALESCE(en.name, s.slug) AS name_en, COALESCE(hi.name, en.name, s.slug) AS name_hi,
                     ps.pricing_type, ps.price_min_paise, ps.price_max_paise, ps.unit
              FROM provider_services ps
              JOIN categories s ON s.id = ps.category_id AND s.is_active
              LEFT JOIN category_translations en ON en.category_id = s.id AND en.locale = 'en'
              LEFT JOIN category_translations hi ON hi.category_id = s.id AND hi.locale = 'hi'
              WHERE ps.provider_id = p.id AND ps.is_active AND {CatalogSql.ServiceOfferedIn("s", "r")}
                AND NOT EXISTS (SELECT 1 FROM categories t WHERE t.id = s.parent_id AND NOT t.is_active)
              ORDER BY ps.price_min_paise NULLS LAST, s.sort_order
              LIMIT 1) m
            WHERE p.status = 'approved' AND p.is_available AND p.deleted_at IS NULL AND p.commission_blocked_at IS NULL
            ORDER BY p.rating_avg DESC, p.rating_count DESC, p.completed_jobs_count DESC, p.id
            LIMIT @Limit
            """, new { Limit = limit }, ct).ConfigureAwait(false))
        .Select(r => new FeaturedProvider(r.ToModel(), r.CityNameEn, r.CityNameHi)).ToList();

    private async Task<List<T>> QueryAsync<T>(string sql, object parameters, CancellationToken ct)
    {
        var connection = await session.GetConnectionAsync(ct).ConfigureAwait(false);
        return (await connection.QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: ct))
            .ConfigureAwait(false)).AsList();
    }

    private sealed class AvailabilityRow
    {
        public bool CityLive { get; set; }
        public bool ServiceOffered { get; set; }
    }

    public async Task<ProviderSearchItem?> GetServiceAsync(Guid providerServiceId, CancellationToken ct) =>
        (await QueryAsync<SearchRow>("""
            SELECT p.id AS Id, u.display_name AS DisplayName, p.business_name AS BusinessName, p.profile_photo_file_id AS PhotoId,
                   p.experience_years AS ExperienceYears, p.rating_avg AS RatingAvg, p.rating_count AS RatingCount,
                   p.completed_jobs_count AS CompletedJobsCount, 0::float8 AS DistanceKm,
                   p.pm_vishwakarma_verified_at IS NOT NULL AS PmVishwakarma,
                   p.account_type AS AccountType, p.team_size_band AS TeamSizeBand,
                   s.id AS ServiceId, COALESCE(en.name, s.slug) AS ServiceNameEn, COALESCE(hi.name, en.name, s.slug) AS ServiceNameHi,
                   ps.pricing_type AS PricingType, ps.price_min_paise AS PriceMinPaise, ps.price_max_paise AS PriceMaxPaise,
                   ps.unit AS Unit, p.visit_fee_waived_above_paise AS VisitFeeWaivedAbovePaise, p.visit_fee_paise AS VisitFeePaise,
                   ps.id AS ProviderServiceId, 1::bigint AS Total
            FROM provider_services ps
            JOIN providers p ON p.id = ps.provider_id
            JOIN users u ON u.id = p.user_id AND u.status = 'active'
            JOIN categories s ON s.id = ps.category_id AND s.is_active
            LEFT JOIN category_translations en ON en.category_id = s.id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = s.id AND hi.locale = 'hi'
            WHERE ps.id = @Id AND ps.is_active AND p.status = 'approved' AND p.is_available AND p.deleted_at IS NULL
              AND p.commission_blocked_at IS NULL
              AND NOT EXISTS (SELECT 1 FROM categories t WHERE t.id = s.parent_id AND NOT t.is_active)
            """, new { Id = providerServiceId }, ct).ConfigureAwait(false)).Select(r => r.ToModel()).FirstOrDefault();

    private sealed class FeaturedRow : SearchRow
    {
        public string CityNameEn { get; set; } = "";
        public string CityNameHi { get; set; } = "";
    }

    private class SearchRow
    {
        public Guid Id { get; set; }
        public string? DisplayName { get; set; }
        public string? BusinessName { get; set; }
        public Guid? PhotoId { get; set; }
        public int? ExperienceYears { get; set; }
        public decimal RatingAvg { get; set; }
        public int RatingCount { get; set; }
        public int CompletedJobsCount { get; set; }
        public double DistanceKm { get; set; }
        public bool PmVishwakarma { get; set; }
        public Guid ServiceId { get; set; }
        public string ServiceNameEn { get; set; } = "";
        public string ServiceNameHi { get; set; } = "";
        public string PricingType { get; set; } = "";
        public long? PriceMinPaise { get; set; }
        public long? PriceMaxPaise { get; set; }
        public string? Unit { get; set; }
        public long? VisitFeeWaivedAbovePaise { get; set; }
        public long? VisitFeePaise { get; set; }
        public Guid ProviderServiceId { get; set; }
        public string AccountType { get; set; } = "individual";
        public string? TeamSizeBand { get; set; }
        public long Total { get; set; }

        public ProviderSearchItem ToModel() => new(Id, DisplayName ?? "", BusinessName, PhotoId, ExperienceYears, RatingAvg, RatingCount,
            CompletedJobsCount, Math.Round(DistanceKm, 1), PmVishwakarma, ServiceId, ServiceNameEn, ServiceNameHi, PricingType,
            PriceMinPaise, PriceMaxPaise, Unit, VisitFeeWaivedAbovePaise, ProviderServiceId, AccountType, TeamSizeBand, VisitFeePaise);
    }
}
