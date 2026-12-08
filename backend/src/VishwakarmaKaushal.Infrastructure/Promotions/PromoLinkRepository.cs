using Dapper;
using VishwakarmaKaushal.Application.Promotions;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Promotions;

public sealed class PromoLinkRepository(DbSession session) : IPromoLinkRepository
{
    /// <summary>Scan days are counted in India's time zone, so "today" matches what admins expect.</summary>
    private const string Today = "(CAST(@Now AS timestamptz) AT TIME ZONE 'Asia/Kolkata')::date";

    private const string AdminSelect = $"""
        SELECT l.id AS Id, l.code AS Code, l.name AS Name, l.target_path AS TargetPath, l.is_active AS IsActive,
               l.starts_at AS StartsAt, l.ends_at AS EndsAt,
               COALESCE((SELECT sum(s.scans) FROM promo_link_daily_scans s WHERE s.link_id = l.id), 0) AS TotalScans,
               COALESCE((SELECT sum(s.scans) FROM promo_link_daily_scans s
                         WHERE s.link_id = l.id AND s.day > {Today} - 30), 0) AS ScansLast30Days,
               (SELECT max(s.day) FROM promo_link_daily_scans s WHERE s.link_id = l.id AND s.scans > 0) AS LastScanOn,
               l.created_at AS CreatedAt, COALESCE(u.display_name, u.phone_e164) AS UpdatedByName
        FROM promo_links l
        LEFT JOIN users u ON u.id = l.updated_by
        """;

    public async Task<string?> ScanAsync(string code, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // One statement: find the active link and count today's scan.
        var rows = await QueryAsync<string>($"""
            WITH link AS (
              SELECT id, target_path FROM promo_links
              WHERE code = @Code AND is_active
                AND (starts_at IS NULL OR starts_at <= @Now)
                AND (ends_at IS NULL OR ends_at > @Now)
            ), counted AS (
              INSERT INTO promo_link_daily_scans (link_id, day, scans)
              SELECT id, {Today}, 1 FROM link
              ON CONFLICT (link_id, day) DO UPDATE SET scans = promo_link_daily_scans.scans + 1
            )
            SELECT target_path FROM link
            """, new { Code = code, Now = now.ToUniversalTime() }, cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0];
    }

    public async Task<IReadOnlyList<AdminPromoLink>> ListAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        (await QueryAsync<Row>(AdminSelect + " ORDER BY l.created_at DESC", new { Now = now.ToUniversalTime() }, cancellationToken)
            .ConfigureAwait(false)).Select(r => r.ToModel()).ToList();

    public async Task<AdminPromoLink?> GetAsync(Guid id, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<Row>(AdminSelect + " WHERE l.id = @Id", new { Id = id, Now = now.ToUniversalTime() }, cancellationToken)
            .ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0].ToModel();
    }

    public async Task<IReadOnlyList<PromoLinkDay>> GetDailyScansAsync(Guid id, int days, DateTimeOffset now, CancellationToken cancellationToken) =>
        (await QueryAsync<DayRow>($"""
            SELECT d::date AS Day, COALESCE(s.scans, 0) AS Scans
            FROM generate_series({Today} - (@Days - 1), {Today}, interval '1 day') AS d
            LEFT JOIN promo_link_daily_scans s ON s.link_id = @Id AND s.day = d::date
            ORDER BY d
            """, new { Id = id, Days = days, Now = now.ToUniversalTime() }, cancellationToken).ConfigureAwait(false))
        .Select(r => new PromoLinkDay(DateOnly.FromDateTime(r.Day), r.Scans)).ToList();

    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM promo_links WHERE code = @Code)", new { Code = code }, cancellationToken)
            .ConfigureAwait(false))[0];

    public Task CreateAsync(Guid id, string code, PromoLinkInput input, Guid adminId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        return ExecuteAsync("""
            INSERT INTO promo_links (id, code, name, target_path, is_active, starts_at, ends_at, created_by, updated_by)
            VALUES (@Id, @Code, @Name, @TargetPath, @IsActive, @StartsAt, @EndsAt, @AdminId, @AdminId)
            """, new
        {
            Id = id,
            Code = code,
            input.Name,
            input.TargetPath,
            IsActive = input.IsActive ?? true,
            StartsAt = input.StartsAt?.ToUniversalTime(),
            EndsAt = input.EndsAt?.ToUniversalTime(),
            AdminId = adminId,
        }, cancellationToken);
    }

    public Task UpdateAsync(Guid id, PromoLinkInput input, Guid adminId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        return ExecuteAsync("""
            UPDATE promo_links
            SET name = @Name, target_path = @TargetPath, is_active = @IsActive, starts_at = @StartsAt, ends_at = @EndsAt,
                updated_by = @AdminId
            WHERE id = @Id
            """, new
        {
            Id = id,
            input.Name,
            input.TargetPath,
            IsActive = input.IsActive ?? true,
            StartsAt = input.StartsAt?.ToUniversalTime(),
            EndsAt = input.EndsAt?.ToUniversalTime(),
            AdminId = adminId,
        }, cancellationToken);
    }

    private async Task<List<T>> QueryAsync<T>(string sql, object parameters, CancellationToken cancellationToken)
    {
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        return (await connection.QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: cancellationToken))
            .ConfigureAwait(false)).AsList();
    }

    private async Task ExecuteAsync(string sql, object parameters, CancellationToken cancellationToken)
    {
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        await connection.ExecuteAsync(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string TargetPath { get; set; } = "";
        public bool IsActive { get; set; }
        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }
        public long TotalScans { get; set; }
        public long ScansLast30Days { get; set; }
        public DateTime? LastScanOn { get; set; }
        public DateTime CreatedAt { get; set; }
        public string? UpdatedByName { get; set; }

        public AdminPromoLink ToModel() => new(Id, Code, Name, TargetPath, IsActive, DbTime.ToOffset(StartsAt), DbTime.ToOffset(EndsAt),
            TotalScans, ScansLast30Days, LastScanOn is { } last ? DateOnly.FromDateTime(last) : null, DbTime.ToOffset(CreatedAt), UpdatedByName);
    }

    private sealed class DayRow
    {
        public DateTime Day { get; set; }
        public int Scans { get; set; }
    }
}
