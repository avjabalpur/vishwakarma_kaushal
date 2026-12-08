using Dapper;
using VishwakarmaKaushal.Application.Announcements;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Announcements;

public sealed class AnnouncementRepository(DbSession session) : IAnnouncementRepository
{
    private const string AdminSelect = """
        SELECT a.id AS Id, a.title_en AS TitleEn, a.title_hi AS TitleHi, a.body_en AS BodyEn, a.body_hi AS BodyHi,
               a.link_path AS LinkPath, a.link_label_en AS LinkLabelEn, a.link_label_hi AS LinkLabelHi,
               a.tone AS Tone, a.audience AS Audience, a.region_id AS RegionId,
               ren.name AS RegionNameEn, COALESCE(rhi.name, ren.name) AS RegionNameHi,
               a.starts_at AS StartsAt, a.ends_at AS EndsAt, a.priority AS Priority, a.is_dismissible AS IsDismissible,
               a.is_active AS IsActive, a.updated_at AS UpdatedAt, COALESCE(u.display_name, u.phone_e164) AS UpdatedByName
        FROM announcements a
        LEFT JOIN region_translations ren ON ren.region_id = a.region_id AND ren.locale = 'en'
        LEFT JOIN region_translations rhi ON rhi.region_id = a.region_id AND rhi.locale = 'hi'
        LEFT JOIN users u ON u.id = a.updated_by
        """;

    public async Task<IReadOnlyList<PublicAnnouncement>> GetActiveAsync(IReadOnlyCollection<string> audiences, Guid? regionId, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(audiences);
        var rows = await QueryAsync<PublicRow>("""
            SELECT id AS Id, title_en AS TitleEn, COALESCE(title_hi, title_en) AS TitleHi,
                   body_en AS BodyEn, COALESCE(body_hi, body_en) AS BodyHi, link_path AS LinkPath,
                   link_label_en AS LinkLabelEn, COALESCE(link_label_hi, link_label_en) AS LinkLabelHi,
                   tone AS Tone, audience AS Audience, priority AS Priority, is_dismissible AS IsDismissible
            FROM announcements
            WHERE is_active
              AND audience = ANY(@Audiences)
              AND (region_id IS NULL OR region_id = @RegionId)
              AND (starts_at IS NULL OR starts_at <= @Now)
              AND (ends_at IS NULL OR ends_at > @Now)
            ORDER BY priority DESC, created_at DESC
            LIMIT 20
            """, new { Audiences = audiences.ToArray(), RegionId = regionId, Now = now.ToUniversalTime() }, cancellationToken).ConfigureAwait(false);
        return rows.Select(r => new PublicAnnouncement(r.Id, r.TitleEn, r.TitleHi, r.BodyEn, r.BodyHi, r.LinkPath, r.LinkLabelEn,
            r.LinkLabelHi, r.Tone, r.Audience, r.Priority, r.IsDismissible)).ToList();
    }

    public async Task<IReadOnlyList<AdminAnnouncement>> ListAsync(CancellationToken cancellationToken) =>
        (await QueryAsync<AdminRow>(AdminSelect + " ORDER BY a.is_active DESC, a.priority DESC, a.created_at DESC", new { }, cancellationToken)
            .ConfigureAwait(false)).Select(r => r.ToModel()).ToList();

    public async Task<AdminAnnouncement?> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<AdminRow>(AdminSelect + " WHERE a.id = @Id", new { Id = id }, cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : rows[0].ToModel();
    }

    public async Task<bool> CityExistsAsync(Guid regionId, CancellationToken cancellationToken) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM regions WHERE id = @Id AND kind = 'city')", new { Id = regionId }, cancellationToken)
            .ConfigureAwait(false))[0];

    public Task CreateAsync(Guid id, AnnouncementInput input, Guid adminId, CancellationToken cancellationToken) =>
        ExecuteAsync("""
            INSERT INTO announcements (id, title_en, title_hi, body_en, body_hi, link_path, link_label_en, link_label_hi, tone, audience,
                                       region_id, starts_at, ends_at, priority, is_dismissible, is_active, created_by, updated_by)
            VALUES (@Id, @TitleEn, @TitleHi, @BodyEn, @BodyHi, @LinkPath, @LinkLabelEn, @LinkLabelHi, @Tone, @Audience,
                    @RegionId, @StartsAt, @EndsAt, @Priority, @IsDismissible, @IsActive, @AdminId, @AdminId)
            """, Parameters(id, input, adminId), cancellationToken);

    public Task UpdateAsync(Guid id, AnnouncementInput input, Guid adminId, CancellationToken cancellationToken) =>
        ExecuteAsync("""
            UPDATE announcements
            SET title_en = @TitleEn, title_hi = @TitleHi, body_en = @BodyEn, body_hi = @BodyHi, link_path = @LinkPath,
                link_label_en = @LinkLabelEn, link_label_hi = @LinkLabelHi, tone = @Tone, audience = @Audience,
                region_id = @RegionId, starts_at = @StartsAt, ends_at = @EndsAt, priority = @Priority,
                is_dismissible = @IsDismissible, is_active = @IsActive, updated_by = @AdminId
            WHERE id = @Id
            """, Parameters(id, input, adminId), cancellationToken);

    private static object Parameters(Guid id, AnnouncementInput input, Guid adminId)
    {
        ArgumentNullException.ThrowIfNull(input);
        return new
        {
            Id = id,
            input.TitleEn,
            input.TitleHi,
            input.BodyEn,
            input.BodyHi,
            input.LinkPath,
            input.LinkLabelEn,
            input.LinkLabelHi,
            input.Tone,
            input.Audience,
            input.RegionId,
            StartsAt = input.StartsAt?.ToUniversalTime(),
            EndsAt = input.EndsAt?.ToUniversalTime(),
            Priority = (short)(input.Priority ?? 0),
            IsDismissible = input.IsDismissible ?? true,
            IsActive = input.IsActive ?? true,
            AdminId = adminId,
        };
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

    private sealed class PublicRow
    {
        public Guid Id { get; set; }
        public string TitleEn { get; set; } = "";
        public string TitleHi { get; set; } = "";
        public string? BodyEn { get; set; }
        public string? BodyHi { get; set; }
        public string? LinkPath { get; set; }
        public string? LinkLabelEn { get; set; }
        public string? LinkLabelHi { get; set; }
        public string Tone { get; set; } = "";
        public string Audience { get; set; } = "";
        public short Priority { get; set; }
        public bool IsDismissible { get; set; }
    }

    private sealed class AdminRow
    {
        public Guid Id { get; set; }
        public string TitleEn { get; set; } = "";
        public string? TitleHi { get; set; }
        public string? BodyEn { get; set; }
        public string? BodyHi { get; set; }
        public string? LinkPath { get; set; }
        public string? LinkLabelEn { get; set; }
        public string? LinkLabelHi { get; set; }
        public string Tone { get; set; } = "";
        public string Audience { get; set; } = "";
        public Guid? RegionId { get; set; }
        public string? RegionNameEn { get; set; }
        public string? RegionNameHi { get; set; }
        public DateTime? StartsAt { get; set; }
        public DateTime? EndsAt { get; set; }
        public short Priority { get; set; }
        public bool IsDismissible { get; set; }
        public bool IsActive { get; set; }
        public DateTime UpdatedAt { get; set; }
        public string? UpdatedByName { get; set; }

        public AdminAnnouncement ToModel() => new(Id, TitleEn, TitleHi, BodyEn, BodyHi, LinkPath, LinkLabelEn, LinkLabelHi, Tone, Audience,
            RegionId, RegionNameEn, RegionNameHi, DbTime.ToOffset(StartsAt), DbTime.ToOffset(EndsAt), Priority, IsDismissible, IsActive,
            DbTime.ToOffset(UpdatedAt), UpdatedByName);
    }
}
