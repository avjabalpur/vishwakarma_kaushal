using Dapper;
using VishwakarmaKaushal.Application.Admin;
using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Admin;

public sealed class AdminReadRepository(DbSession session) : IAdminReadRepository
{
    public async Task<AdminStats> GetStatsAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT
              (SELECT count(*) FROM users WHERE status <> 'deleted') AS Users,
              (SELECT count(*) FROM providers WHERE status = 'approved' AND deleted_at IS NULL) AS ApprovedProviders,
              (SELECT count(*) FROM verification_applications WHERE status IN ('submitted', 'under_review')) AS PendingApplications,
              (SELECT count(*) FROM service_requests WHERE status IN ('open', 'quoted')) AS OpenRequests,
              (SELECT count(*) FROM bookings WHERE status IN ('requested', 'confirmed', 'in_progress')) AS ActiveBookings,
              (SELECT count(*) FROM complaints WHERE status IN ('open', 'in_review')) AS OpenComplaints
            """;
        var row = await QuerySingleAsync<StatsRow>(sql, null, cancellationToken).ConfigureAwait(false);
        return new AdminStats(row.Users, row.ApprovedProviders, row.PendingApplications, row.OpenRequests, row.ActiveBookings, row.OpenComplaints);
    }

    public async Task<PagedResult<AdminUserListItem>> GetUsersAsync(string? search, string? role, string? status, PageRequest page, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(page);
        const string sql = """
            SELECT u.id AS Id, u.phone_e164 AS Phone, u.display_name AS DisplayName, u.status AS Status,
                   u.created_at AS CreatedAt, u.last_login_at AS LastLoginAt,
                   COALESCE(array_agg(ur.role_code ORDER BY ur.role_code) FILTER (WHERE ur.role_code IS NOT NULL), '{}') AS Roles,
                   count(*) OVER () AS Total
            FROM users u
            LEFT JOIN user_roles ur ON ur.user_id = u.id
            WHERE u.status <> 'deleted'
              AND (@Search IS NULL OR u.phone_e164 LIKE '%' || @Search || '%' OR u.display_name ILIKE '%' || @Search || '%')
              AND (@Role IS NULL OR EXISTS (SELECT 1 FROM user_roles r WHERE r.user_id = u.id AND r.role_code = @Role))
              AND (@Status IS NULL OR u.status = @Status)
            GROUP BY u.id
            ORDER BY u.created_at DESC
            LIMIT @Take OFFSET @Skip
            """;
        var rows = await QueryAsync<UserRow>(sql, new
        {
            Search = search is null ? null : EscapeLike(search),
            Role = role,
            Status = status,
            Take = page.PageSize,
            page.Skip,
        }, cancellationToken).ConfigureAwait(false);

        var items = rows.Select(r => new AdminUserListItem(r.Id, r.Phone, r.DisplayName, r.Status, r.Roles,
            DbTime.ToOffset(r.CreatedAt), DbTime.ToOffset(r.LastLoginAt))).ToList();
        return new PagedResult<AdminUserListItem>(items, page.Page, page.PageSize, rows.FirstOrDefault()?.Total ?? 0);
    }

    public async Task<AdminUserDetail?> GetUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT u.id AS Id, u.phone_e164 AS Phone, u.display_name AS DisplayName, u.preferred_locale AS PreferredLocale,
                   u.status AS Status, u.created_at AS CreatedAt, u.last_login_at AS LastLoginAt,
                   COALESCE(array_agg(DISTINCT ur.role_code) FILTER (WHERE ur.role_code IS NOT NULL), '{}') AS Roles,
                   COALESCE(array_agg(DISTINCT rp.permission_code) FILTER (WHERE rp.permission_code IS NOT NULL), '{}') AS Permissions,
                   EXISTS (SELECT 1 FROM providers p WHERE p.user_id = u.id) AS HasProviderProfile
            FROM users u
            LEFT JOIN user_roles ur ON ur.user_id = u.id
            LEFT JOIN role_permissions rp ON rp.role_code = ur.role_code
            WHERE u.id = @Id AND u.status <> 'deleted'
            GROUP BY u.id
            """;
        var rows = await QueryAsync<UserDetailRow>(sql, new { Id = userId }, cancellationToken).ConfigureAwait(false);
        var r = rows.FirstOrDefault();
        return r is null
            ? null
            : new AdminUserDetail(r.Id, r.Phone, r.DisplayName, r.PreferredLocale, r.Status, r.Roles, r.Permissions,
                r.HasProviderProfile, DbTime.ToOffset(r.CreatedAt), DbTime.ToOffset(r.LastLoginAt));
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT r.code AS Code, r.name AS Name, r.description AS Description, r.is_system AS IsSystem,
                   COALESCE(array_agg(rp.permission_code ORDER BY rp.permission_code) FILTER (WHERE rp.permission_code IS NOT NULL), '{}') AS Permissions,
                   (SELECT count(*) FROM user_roles ur WHERE ur.role_code = r.code) AS UserCount
            FROM roles r
            LEFT JOIN role_permissions rp ON rp.role_code = r.code
            GROUP BY r.code
            ORDER BY r.is_system DESC, r.code
            """;
        var rows = await QueryAsync<RoleRow>(sql, null, cancellationToken).ConfigureAwait(false);
        return rows.Select(r => new RoleDto(r.Code, r.Name, r.Description, r.IsSystem, r.Permissions, r.UserCount)).ToList();
    }

    public async Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken) =>
        (await QueryAsync<PermissionDto>("SELECT code AS Code, description AS Description FROM permissions ORDER BY code", null, cancellationToken)
            .ConfigureAwait(false)).ToList();

    public async Task<IReadOnlyList<AdminCategory>> GetCategoriesAsync(CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<CategoryRow>(CategorySql.Select + " ORDER BY c.parent_id NULLS FIRST, c.sort_order, c.slug", null, cancellationToken)
            .ConfigureAwait(false);
        return rows.Select(CategorySql.Map).ToList();
    }

    public async Task<IReadOnlyList<AdminRegion>> GetRegionsAsync(CancellationToken cancellationToken) =>
        (await QueryAsync<RegionRow>(RegionSql.Select + " WHERE r.kind IN ('state', 'city') ORDER BY r.parent_id NULLS FIRST, en.name", null, cancellationToken)
            .ConfigureAwait(false)).Select(RegionSql.Map).ToList();

    public async Task<PagedResult<AuditLogItem>> GetAuditLogAsync(string? entityType, PageRequest page, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(page);
        const string sql = """
            SELECT a.id AS Id, a.occurred_at AS OccurredAt, a.actor_user_id AS ActorUserId, u.phone_e164 AS ActorPhone,
                   a.actor_role AS ActorRole, a.action AS Action, a.entity_type AS EntityType, a.entity_id AS EntityId,
                   a.changes::text AS Changes, count(*) OVER () AS Total
            FROM audit_log a
            LEFT JOIN users u ON u.id = a.actor_user_id
            WHERE (@EntityType IS NULL OR a.entity_type = @EntityType)
            ORDER BY a.occurred_at DESC
            LIMIT @Take OFFSET @Skip
            """;
        var rows = await QueryAsync<AuditRow>(sql, new { EntityType = entityType, Take = page.PageSize, page.Skip }, cancellationToken)
            .ConfigureAwait(false);
        var items = rows.Select(r => new AuditLogItem(r.Id, DbTime.ToOffset(r.OccurredAt), r.ActorUserId, r.ActorPhone, r.ActorRole,
            r.Action, r.EntityType, r.EntityId, r.Changes)).ToList();
        return new PagedResult<AuditLogItem>(items, page.Page, page.PageSize, rows.FirstOrDefault()?.Total ?? 0);
    }

    private static string EscapeLike(string value) => value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");

    private async Task<List<T>> QueryAsync<T>(string sql, object? parameters, CancellationToken cancellationToken)
    {
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        return (await connection.QueryAsync<T>(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: cancellationToken))
            .ConfigureAwait(false)).AsList();
    }

    private async Task<T> QuerySingleAsync<T>(string sql, object? parameters, CancellationToken cancellationToken)
    {
        var connection = await session.GetConnectionAsync(cancellationToken).ConfigureAwait(false);
        return await connection.QuerySingleAsync<T>(new CommandDefinition(sql, parameters, session.Transaction, cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }

    // Row classes use settable properties: Dapper's constructor mapping cannot convert PostgreSQL arrays.
    private sealed class StatsRow
    {
        public long Users { get; set; }
        public long ApprovedProviders { get; set; }
        public long PendingApplications { get; set; }
        public long OpenRequests { get; set; }
        public long ActiveBookings { get; set; }
        public long OpenComplaints { get; set; }
    }

    private sealed class UserRow
    {
        public Guid Id { get; set; }
        public string Phone { get; set; } = "";
        public string? DisplayName { get; set; }
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public string[] Roles { get; set; } = [];
        public long Total { get; set; }
    }

    private sealed class UserDetailRow
    {
        public Guid Id { get; set; }
        public string Phone { get; set; } = "";
        public string? DisplayName { get; set; }
        public string PreferredLocale { get; set; } = "en";
        public string Status { get; set; } = "";
        public DateTime CreatedAt { get; set; }
        public DateTime? LastLoginAt { get; set; }
        public string[] Roles { get; set; } = [];
        public string[] Permissions { get; set; } = [];
        public bool HasProviderProfile { get; set; }
    }

    private sealed class RoleRow
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public bool IsSystem { get; set; }
        public string[] Permissions { get; set; } = [];
        public long UserCount { get; set; }
    }

    private sealed class AuditRow
    {
        public Guid Id { get; set; }
        public DateTime OccurredAt { get; set; }
        public Guid? ActorUserId { get; set; }
        public string? ActorPhone { get; set; }
        public string ActorRole { get; set; } = "";
        public string Action { get; set; } = "";
        public string EntityType { get; set; } = "";
        public Guid EntityId { get; set; }
        public string Changes { get; set; } = "{}";
        public long Total { get; set; }
    }
}

/// <summary>Category query shared by the admin read and write stores.</summary>
internal static class CategorySql
{
    public const string Select = """
        SELECT c.id AS Id, c.parent_id AS ParentId, c.slug AS Slug, c.icon AS Icon, c.sort_order AS SortOrder,
               c.is_active AS IsActive, COALESCE(en.name, c.slug) AS NameEn, COALESCE(hi.name, en.name, c.slug) AS NameHi,
               COALESCE(hi.is_reviewed, false) AS HindiReviewed
        FROM categories c
        LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
        LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
        """;

    public static AdminCategory Map(CategoryRow r) =>
        new(r.Id, r.ParentId, r.Slug, r.Icon, r.SortOrder, r.IsActive, r.NameEn, r.NameHi, r.HindiReviewed);
}

internal sealed class CategoryRow
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string Slug { get; set; } = "";
    public string? Icon { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public string NameEn { get; set; } = "";
    public string NameHi { get; set; } = "";
    public bool HindiReviewed { get; set; }
}

internal static class RegionSql
{
    public const string Select = """
        SELECT r.id AS Id, r.parent_id AS ParentId, r.kind AS Kind, r.slug AS Slug,
               COALESCE(en.name, r.slug) AS NameEn, COALESCE(hi.name, en.name, r.slug) AS NameHi,
               COALESCE(hi.is_reviewed, false) AS HindiReviewed,
               ST_Y(r.center::geometry) AS Latitude, ST_X(r.center::geometry) AS Longitude,
               r.operating_status AS OperatingStatus, r.service_radius_km AS ServiceRadiusKm,
               (SELECT count(*) FROM providers p WHERE p.base_region_id = r.id AND p.deleted_at IS NULL AND p.status = 'approved') AS ApprovedProviders,
               (SELECT count(*) FROM providers p WHERE p.base_region_id = r.id AND p.deleted_at IS NULL AND p.status = 'onboarding') AS OtherProviders
        FROM regions r
        LEFT JOIN region_translations en ON en.region_id = r.id AND en.locale = 'en'
        LEFT JOIN region_translations hi ON hi.region_id = r.id AND hi.locale = 'hi'
        """;

    public static AdminRegion Map(RegionRow r) =>
        new(r.Id, r.ParentId, r.Kind, r.Slug, r.NameEn, r.NameHi, r.HindiReviewed, r.Latitude, r.Longitude, r.OperatingStatus,
            r.ServiceRadiusKm, r.ApprovedProviders, r.OtherProviders);
}

internal sealed class RegionRow
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string Kind { get; set; } = "";
    public string Slug { get; set; } = "";
    public string NameEn { get; set; } = "";
    public string NameHi { get; set; } = "";
    public bool HindiReviewed { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string OperatingStatus { get; set; } = "";
    public short ServiceRadiusKm { get; set; }
    public long ApprovedProviders { get; set; }
    public long OtherProviders { get; set; }
}
