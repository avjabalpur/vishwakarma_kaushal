using Dapper;
using VishwakarmaKaushal.Application.Catalog;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Catalog;

public sealed class CatalogRepository(DbSession session) : ICatalogRepository
{
    public async Task<IReadOnlyList<CategoryItem>> GetActiveCategoriesAsync(Guid? cityId, IReadOnlyCollection<string> statuses,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(statuses);

        // A service is listed only when its trade is active too. For a city, a trade is listed when at least one of
        // its services is offered there.
        var sql = $"""
            SELECT c.id AS Id, c.parent_id AS ParentId, c.slug AS Slug, c.icon AS Icon, c.sort_order AS SortOrder,
                   COALESCE(en.name, c.slug) AS NameEn, COALESCE(hi.name, en.name, c.slug) AS NameHi
            FROM categories c
            LEFT JOIN categories p ON p.id = c.parent_id
            LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
            WHERE c.is_active AND (p.id IS NULL OR p.is_active)
              AND (CAST(@CityId AS uuid) IS NULL OR EXISTS (
                    SELECT 1 FROM categories s
                    JOIN regions r ON r.id = @CityId AND r.kind = 'city' AND r.operating_status = ANY(@Statuses)
                    WHERE s.is_active AND s.parent_id IS NOT NULL AND (s.id = c.id OR s.parent_id = c.id)
                      AND {CatalogSql.ServiceOfferedIn("s", "r")}))
            ORDER BY c.parent_id NULLS FIRST, c.sort_order, c.slug
            """;
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<CategoryRow>(new CommandDefinition(sql, new { CityId = cityId, Statuses = statuses.ToArray() },
            cancellationToken: cancellationToken)).ConfigureAwait(false);
        return rows.Select(r => new CategoryItem(r.Id, r.ParentId, r.Slug, r.Icon, r.SortOrder, r.NameEn, r.NameHi)).ToList();
    }

    public async Task<IReadOnlyList<RegionItem>> GetOfferedRegionsAsync(IReadOnlyCollection<string> statuses, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT r.id AS Id, r.parent_id AS ParentId, r.kind AS Kind, r.slug AS Slug,
                   COALESCE(en.name, r.slug) AS NameEn, COALESCE(hi.name, en.name, r.slug) AS NameHi,
                   ST_Y(r.center::geometry) AS Latitude, ST_X(r.center::geometry) AS Longitude
            FROM regions r
            LEFT JOIN region_translations en ON en.region_id = r.id AND en.locale = 'en'
            LEFT JOIN region_translations hi ON hi.region_id = r.id AND hi.locale = 'hi'
            WHERE (r.kind = 'city' AND r.operating_status = ANY(@Statuses))
               OR (r.kind = 'state' AND EXISTS (SELECT 1 FROM regions c
                                                 WHERE c.parent_id = r.id AND c.kind = 'city' AND c.operating_status = ANY(@Statuses)))
            ORDER BY r.parent_id NULLS FIRST, en.name
            """;
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        var rows = await connection.QueryAsync<RegionRow>(new CommandDefinition(sql, new { Statuses = statuses.ToArray() }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);
        return rows.Select(r => new RegionItem(r.Id, r.ParentId, r.Kind, r.Slug, r.NameEn, r.NameHi, r.Latitude, r.Longitude)).ToList();
    }

    private sealed class CategoryRow
    {
        public Guid Id { get; set; }
        public Guid? ParentId { get; set; }
        public string Slug { get; set; } = "";
        public string? Icon { get; set; }
        public int SortOrder { get; set; }
        public string NameEn { get; set; } = "";
        public string NameHi { get; set; } = "";
    }

    private sealed class RegionRow
    {
        public Guid Id { get; set; }
        public Guid? ParentId { get; set; }
        public string Kind { get; set; } = "";
        public string Slug { get; set; } = "";
        public string NameEn { get; set; } = "";
        public string NameHi { get; set; } = "";
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
    }
}
