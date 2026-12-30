using Dapper;
using VishwakarmaKaushal.Application.Admin;
using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Infrastructure.Common;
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
              (SELECT count(*) FROM complaints WHERE status IN ('open', 'in_review')) AS OpenComplaints,
              (SELECT count(*) FROM verification_applications
                 WHERE status IN ('submitted', 'under_review') AND submitted_at < now() - interval '2 days') AS ApplicationsWaitingOverTwoDays,
              (SELECT count(*) FROM providers WHERE status = 'approved' AND approved_at >= now() - interval '7 days') AS ApprovedThisWeek,
              (SELECT count(*) FROM providers WHERE status = 'onboarding' AND deleted_at IS NULL) AS RegisteringProviders,
              (SELECT count(*) FROM providers WHERE status = 'suspended' AND deleted_at IS NULL) AS SuspendedProviders,
              (SELECT count(*) FROM providers p WHERE p.status IN ('onboarding', 'approved') AND p.deleted_at IS NULL
                 AND NOT EXISTS (SELECT 1 FROM provider_joining_fees f WHERE f.provider_id = p.id)) AS FeesPending,
              (SELECT count(*) FROM providers p WHERE p.status = 'approved' AND p.deleted_at IS NULL
                 AND NOT EXISTS (SELECT 1 FROM provider_welcome_kits k WHERE k.provider_id = p.id)) AS KitsToSend
            """;
        var row = await QuerySingleAsync<StatsRow>(sql, null, cancellationToken).ConfigureAwait(false);
        return new AdminStats(row.Users, row.ApprovedProviders, row.PendingApplications, row.OpenRequests, row.ActiveBookings, row.OpenComplaints,
            row.ApplicationsWaitingOverTwoDays, row.ApprovedThisWeek, row.RegisteringProviders, row.SuspendedProviders, row.FeesPending, row.KitsToSend);
    }

    private static readonly Dictionary<string, string> UserColumns = new()
    {
        ["createdAt"] = "u.created_at",
        ["name"] = "lower(u.display_name)",
        ["phone"] = "u.phone_e164",
        ["lastLogin"] = "u.last_login_at",
    };

    public async Task<PagedResult<AdminUserListItem>> GetUsersAsync(string? role, string? status, ListQuery list, PageRequest page,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        var sql = $$"""
            SELECT u.id AS Id, u.phone_e164 AS Phone, u.display_name AS DisplayName, u.status AS Status,
                   u.created_at AS CreatedAt, u.last_login_at AS LastLoginAt,
                   COALESCE(array_agg(ur.role_code ORDER BY ur.role_code) FILTER (WHERE ur.role_code IS NOT NULL), '{}') AS Roles,
                   count(*) OVER () AS Total
            FROM users u
            LEFT JOIN user_roles ur ON ur.user_id = u.id
            WHERE u.status <> 'deleted'
              AND (@Search::text IS NULL OR u.phone_e164 LIKE @Search OR u.phone_e164 LIKE @Digits OR u.display_name ILIKE @Search)
              AND (@Role IS NULL OR EXISTS (SELECT 1 FROM user_roles r WHERE r.user_id = u.id AND r.role_code = @Role))
              AND (@Status IS NULL OR u.status = @Status)
            GROUP BY u.id
            ORDER BY {{SqlSort.OrderBy(list.Sort, UserColumns, "u.created_at DESC, u.id", "u.id")}}
            LIMIT @Take OFFSET @Skip
            """;
        var rows = await QueryAsync<UserRow>(sql, new
        {
            Search = SqlSort.Contains(list.Search),
            Digits = SqlSort.Digits(list.Search),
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
        (await QueryAsync<PermissionDto>(
            "SELECT code AS Code, description AS Description, code = ANY(@Reserved) AS Reserved FROM permissions ORDER BY code",
            new { Reserved = Permissions.Reserved.ToArray() }, cancellationToken).ConfigureAwait(false)).ToList();

    public async Task<IReadOnlyList<AdminCategory>> GetCategoriesAsync(CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<CategoryRow>(CategorySql.Select + " ORDER BY c.parent_id NULLS FIRST, c.sort_order, c.slug", null, cancellationToken)
            .ConfigureAwait(false);
        return rows.Select(CategorySql.Map).ToList();
    }

    // Both request queues: account type and visit charge.
    private static readonly Dictionary<string, string> RequestColumns = new()
    {
        ["createdAt"] = "r.created_at",
        ["decidedAt"] = "r.decided_at",
        ["name"] = "lower(u.display_name)",
    };

    public async Task<PagedResult<AdminAccountTypeRequest>> GetAccountTypeRequestsAsync(string? status, ListQuery list, PageRequest page,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        // Waiting requests oldest first (the default view); any other status newest first.
        var rows = await QueryAsync<AccountTypeRequestRow>($$"""
            SELECT r.id AS Id, r.provider_id AS ProviderId, COALESCE(u.display_name, '') AS ProviderName, u.phone_e164 AS Phone,
                   p.account_type AS CurrentType, p.business_name AS CurrentBusinessName, p.team_size_band AS CurrentTeamSizeBand,
                   r.requested_type AS RequestedType, r.business_name AS BusinessName, r.team_size_band AS TeamSizeBand, r.note AS Note,
                   r.status AS Status, r.decision_reason AS DecisionReason, d.display_name AS DecidedByName,
                   r.created_at AS CreatedAt, r.decided_at AS DecidedAt, count(*) OVER () AS Total
            FROM account_type_requests r
            JOIN providers p ON p.id = r.provider_id
            JOIN users u ON u.id = p.user_id
            LEFT JOIN users d ON d.id = r.decided_by
            WHERE r.status = COALESCE(@Status, 'pending')
              AND (@Search::text IS NULL OR u.display_name ILIKE @Search OR p.business_name ILIKE @Search OR u.phone_e164 LIKE @Search
                   OR u.phone_e164 LIKE @Digits)
            ORDER BY {{SqlSort.OrderBy(list.Sort, RequestColumns,
                "CASE WHEN COALESCE(@Status, 'pending') = 'pending' THEN r.created_at END, r.created_at DESC, r.id", "r.id")}}
            OFFSET @Skip LIMIT @Take
            """, new { Status = status, Search = SqlSort.Contains(list.Search), Digits = SqlSort.Digits(list.Search), page.Skip, Take = page.PageSize }, cancellationToken).ConfigureAwait(false);
        var items = rows.Select(r => new AdminAccountTypeRequest(r.Id, r.ProviderId, r.ProviderName, r.Phone, r.CurrentType, r.CurrentBusinessName,
            r.CurrentTeamSizeBand, r.RequestedType, r.BusinessName, r.TeamSizeBand, r.Note, r.Status, r.DecisionReason, r.DecidedByName,
            DbTime.ToOffset(r.CreatedAt), DbTime.ToOffset(r.DecidedAt))).ToList();
        return new PagedResult<AdminAccountTypeRequest>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].Total);
    }

    public async Task<PagedResult<AdminVisitFeeRequest>> GetVisitFeeRequestsAsync(string? status, ListQuery list, PageRequest page, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        var rows = await QueryAsync<VisitFeeRequestRow>($$"""
            SELECT r.id AS Id, r.provider_id AS ProviderId, COALESCE(u.display_name, '') AS ProviderName, p.business_name AS BusinessName,
                   u.phone_e164 AS Phone, p.visit_fee_paise AS CurrentVisitFeePaise, p.visit_fee_waived_above_paise AS CurrentWaivedAbovePaise,
                   r.from_visit_fee_paise AS FromVisitFeePaise, r.from_waived_above_paise AS FromWaivedAbovePaise,
                   r.visit_fee_paise AS VisitFeePaise, r.waived_above_paise AS WaivedAbovePaise, r.reason AS Reason, r.status AS Status,
                   r.decision_reason AS DecisionReason, d.display_name AS DecidedByName, r.created_at AS CreatedAt, r.decided_at AS DecidedAt,
                   count(*) OVER () AS Total
            FROM visit_fee_requests r
            JOIN providers p ON p.id = r.provider_id
            JOIN users u ON u.id = p.user_id
            LEFT JOIN users d ON d.id = r.decided_by
            WHERE r.status = COALESCE(@Status, 'pending')
              AND (@Search::text IS NULL OR u.display_name ILIKE @Search OR p.business_name ILIKE @Search OR u.phone_e164 LIKE @Search
                   OR u.phone_e164 LIKE @Digits)
            ORDER BY {{SqlSort.OrderBy(list.Sort, RequestColumns,
                "CASE WHEN COALESCE(@Status, 'pending') = 'pending' THEN r.created_at END, r.created_at DESC, r.id", "r.id")}}
            OFFSET @Skip LIMIT @Take
            """, new { Status = status, Search = SqlSort.Contains(list.Search), Digits = SqlSort.Digits(list.Search), page.Skip, Take = page.PageSize }, cancellationToken).ConfigureAwait(false);
        var items = rows.Select(r => new AdminVisitFeeRequest(r.Id, r.ProviderId, r.ProviderName, r.BusinessName, r.Phone, r.CurrentVisitFeePaise,
            r.CurrentWaivedAbovePaise, r.FromVisitFeePaise, r.FromWaivedAbovePaise, r.VisitFeePaise, r.WaivedAbovePaise, r.Reason, r.Status,
            r.DecisionReason, r.DecidedByName, DbTime.ToOffset(r.CreatedAt), DbTime.ToOffset(r.DecidedAt))).ToList();
        return new PagedResult<AdminVisitFeeRequest>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].Total);
    }

    private static readonly Dictionary<string, string> ProviderColumns = new()
    {
        ["createdAt"] = "p.created_at",
        ["name"] = "lower(COALESCE(p.business_name, u.display_name))",
        ["approvedAt"] = "p.approved_at",
        ["city"] = "en.name",
    };

    public async Task<PagedResult<AdminProviderListItem>> GetProvidersAsync(AdminProviderFilter filter, ListQuery list, PageRequest page,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(filter);
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        var sql = $$"""
            SELECT p.id AS Id, p.user_id AS UserId, COALESCE(u.display_name, '') AS DisplayName, u.phone_e164 AS Phone,
                   p.status AS Status, p.is_available AS IsAvailable,
                   en.name AS CityNameEn, COALESCE(hi.name, en.name) AS CityNameHi,
                   (SELECT count(*)::int FROM provider_services s WHERE s.provider_id = p.id AND s.is_active) AS ServiceCount,
                   (SELECT a.status FROM verification_applications a WHERE a.provider_id = p.id ORDER BY a.created_at DESC LIMIT 1) AS ApplicationStatus,
                   p.created_at AS CreatedAt, p.approved_at AS ApprovedAt,
                   f.status AS JoiningFeeStatus, k.status AS WelcomeKitStatus,
                   p.account_type AS AccountType, p.team_size_band AS TeamSizeBand, p.business_name AS BusinessName,
                   count(*) OVER () AS Total
            FROM providers p
            JOIN users u ON u.id = p.user_id
            LEFT JOIN region_translations en ON en.region_id = p.base_region_id AND en.locale = 'en'
            LEFT JOIN region_translations hi ON hi.region_id = p.base_region_id AND hi.locale = 'hi'
            LEFT JOIN provider_joining_fees f ON f.provider_id = p.id
            LEFT JOIN provider_welcome_kits k ON k.provider_id = p.id
            WHERE p.deleted_at IS NULL
              AND (@Search::text IS NULL OR u.phone_e164 LIKE @Search OR u.phone_e164 LIKE @Digits OR u.display_name ILIKE @Search
                   OR p.business_name ILIKE @Search)
              AND (@Status IS NULL OR p.status = @Status)
              AND (@RegionId IS NULL OR p.base_region_id = @RegionId)
              AND (@CategoryId IS NULL OR EXISTS (
                    SELECT 1 FROM provider_services s JOIN categories c ON c.id = s.category_id
                    WHERE s.provider_id = p.id AND s.is_active AND (c.id = @CategoryId OR c.parent_id = @CategoryId)))
              AND (@FollowUp IS NULL
                   OR (@FollowUp = 'fee_pending' AND p.status <> 'deactivated' AND f.provider_id IS NULL)
                   OR (@FollowUp = 'kit_pending' AND p.status = 'approved' AND k.provider_id IS NULL))
            ORDER BY {{SqlSort.OrderBy(list.Sort, ProviderColumns, "p.created_at DESC, p.id", "p.id")}}
            OFFSET @Skip LIMIT @Take
            """;
        var rows = await QueryAsync<ProviderListRow>(sql, new
        {
            Search = SqlSort.Contains(list.Search),
            Digits = SqlSort.Digits(list.Search),
            filter.Status,
            filter.RegionId,
            filter.CategoryId,
            filter.FollowUp,
            page.Skip,
            Take = page.PageSize,
        }, cancellationToken).ConfigureAwait(false);
        var items = rows.Select(r => new AdminProviderListItem(r.Id, r.UserId, r.DisplayName, r.Phone, r.Status, r.IsAvailable, r.CityNameEn,
            r.CityNameHi, r.ServiceCount, r.ApplicationStatus, DbTime.ToOffset(r.CreatedAt), DbTime.ToOffset(r.ApprovedAt), r.JoiningFeeStatus,
            r.WelcomeKitStatus, r.AccountType, r.TeamSizeBand, r.BusinessName)).ToList();
        return new PagedResult<AdminProviderListItem>(items, page.Page, page.PageSize, rows.Count == 0 ? 0 : rows[0].Total);
    }

    public async Task<PmVishwakarmaStatus> GetPmVishwakarmaAsync(Guid providerId, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<PmVishwakarmaRow>("""
            SELECT EXISTS (
                     SELECT 1 FROM verification_documents d
                     JOIN verification_applications a ON a.id = d.application_id
                     JOIN evidence_types e ON e.id = d.evidence_type_id
                     WHERE a.provider_id = p.id AND e.code = 'pm_vishwakarma_certificate' AND d.removed_at IS NULL) AS HasCertificate,
                   p.pm_vishwakarma_verified_at AS VerifiedAt,
                   COALESCE(v.display_name, v.phone_e164) AS VerifiedByName
            FROM providers p
            LEFT JOIN users v ON v.id = p.pm_vishwakarma_verified_by
            WHERE p.id = @Id
            """, new { Id = providerId }, cancellationToken).ConfigureAwait(false);
        var row = rows.FirstOrDefault();
        return row is null ? new PmVishwakarmaStatus(false, null, null) : new PmVishwakarmaStatus(row.HasCertificate, DbTime.ToOffset(row.VerifiedAt), row.VerifiedByName);
    }

    private sealed class PmVishwakarmaRow
    {
        public bool HasCertificate { get; set; }
        public DateTime? VerifiedAt { get; set; }
        public string? VerifiedByName { get; set; }
    }

    public async Task<AdminProviderAccount?> GetProviderAccountAsync(Guid providerId, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<ProviderAccountRow>("""
            SELECT p.id AS ProviderId, p.user_id AS UserId, u.phone_e164 AS Phone, u.status AS UserStatus,
                   en.name AS CityNameEn, COALESCE(hi.name, en.name) AS CityNameHi,
                   p.created_at AS CreatedAt, p.approved_at AS ApprovedAt, p.suspended_at AS SuspendedAt
            FROM providers p
            JOIN users u ON u.id = p.user_id
            LEFT JOIN region_translations en ON en.region_id = p.base_region_id AND en.locale = 'en'
            LEFT JOIN region_translations hi ON hi.region_id = p.base_region_id AND hi.locale = 'hi'
            WHERE p.id = @Id AND p.deleted_at IS NULL
            """, new { Id = providerId }, cancellationToken).ConfigureAwait(false);
        if (rows.Count == 0) return null;
        var r = rows[0];
        return new AdminProviderAccount(r.ProviderId, r.UserId, r.Phone, r.UserStatus, r.CityNameEn, r.CityNameHi,
            DbTime.ToOffset(r.CreatedAt), DbTime.ToOffset(r.ApprovedAt), DbTime.ToOffset(r.SuspendedAt));
    }

    public async Task<IReadOnlyList<AdminProviderApplication>> GetProviderApplicationsAsync(Guid providerId, CancellationToken cancellationToken) =>
        (await QueryAsync<ProviderApplicationRow>("""
            SELECT id AS Id, status AS Status, submitted_at AS SubmittedAt, decided_at AS DecidedAt, decision_reason AS DecisionReason
            FROM verification_applications WHERE provider_id = @Id ORDER BY created_at DESC
            """, new { Id = providerId }, cancellationToken).ConfigureAwait(false))
        .Select(r => new AdminProviderApplication(r.Id, r.Status, DbTime.ToOffset(r.SubmittedAt), DbTime.ToOffset(r.DecidedAt), r.DecisionReason))
        .ToList();

    public async Task<JoiningFeeDto?> GetJoiningFeeAsync(Guid providerId, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<JoiningFeeRow>("""
            SELECT f.status AS Status, f.amount_paise AS AmountPaise, f.method AS Method, f.reference AS Reference,
                   f.received_on AS ReceivedOn, f.note AS Note, COALESCE(u.display_name, u.phone_e164) AS RecordedByName,
                   f.recorded_at AS RecordedAt
            FROM provider_joining_fees f LEFT JOIN users u ON u.id = f.recorded_by
            WHERE f.provider_id = @Id
            """, new { Id = providerId }, cancellationToken).ConfigureAwait(false);
        if (rows.Count == 0) return null;
        var r = rows[0];
        return new JoiningFeeDto(r.Status, r.AmountPaise, r.Method, r.Reference, r.ReceivedOn is { } on ? DateOnly.FromDateTime(on) : null,
            r.Note, r.RecordedByName, DbTime.ToOffset(r.RecordedAt));
    }

    public async Task<WelcomeKitDto?> GetWelcomeKitAsync(Guid providerId, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<WelcomeKitRow>("""
            SELECT k.status AS Status, k.sent_on AS SentOn, k.delivered_on AS DeliveredOn, k.note AS Note,
                   COALESCE(u.display_name, u.phone_e164) AS UpdatedByName, k.updated_at AS UpdatedAt
            FROM provider_welcome_kits k LEFT JOIN users u ON u.id = k.updated_by
            WHERE k.provider_id = @Id
            """, new { Id = providerId }, cancellationToken).ConfigureAwait(false);
        if (rows.Count == 0) return null;
        var r = rows[0];
        return new WelcomeKitDto(r.Status, DateOnly.FromDateTime(r.SentOn), r.DeliveredOn is { } d ? DateOnly.FromDateTime(d) : null, r.Note,
            r.UpdatedByName, DbTime.ToOffset(r.UpdatedAt));
    }

    public async Task<IReadOnlyList<AdminEvidenceType>> GetEvidenceTypesAsync(CancellationToken cancellationToken) =>
        (await QueryAsync<EvidenceTypeRow>(EvidenceTypeSql.Select + " ORDER BY e.sort_order, e.code", null, cancellationToken).ConfigureAwait(false))
        .Select(EvidenceTypeSql.Map).ToList();

    public async Task<IReadOnlyList<CityProviderCount>> GetTopCitiesAsync(int count, CancellationToken cancellationToken) =>
        await QueryAsync<CityProviderCount>("""
            SELECT r.id AS RegionId, COALESCE(en.name, r.slug) AS NameEn, COALESCE(hi.name, en.name, r.slug) AS NameHi,
                   count(*) AS ApprovedProviders
            FROM providers p
            JOIN regions r ON r.id = p.base_region_id
            LEFT JOIN region_translations en ON en.region_id = r.id AND en.locale = 'en'
            LEFT JOIN region_translations hi ON hi.region_id = r.id AND hi.locale = 'hi'
            WHERE p.status = 'approved' AND p.deleted_at IS NULL
            GROUP BY r.id, en.name, hi.name
            ORDER BY count(*) DESC, en.name
            LIMIT @Count
            """, new { Count = count }, cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<AdminRegion>> GetRegionsAsync(CancellationToken cancellationToken) =>
        (await QueryAsync<RegionRow>(RegionSql.Select + " WHERE r.kind IN ('state', 'city') ORDER BY r.parent_id NULLS FIRST, en.name", null, cancellationToken)
            .ConfigureAwait(false)).Select(RegionSql.Map).ToList();

    public async Task<AdminRegionServices?> GetRegionServicesAsync(Guid cityId, CancellationToken cancellationToken)
    {
        var scope = await QueryAsync<string>("SELECT service_scope FROM regions WHERE id = @Id AND kind = 'city'", new { Id = cityId }, cancellationToken)
            .ConfigureAwait(false);
        if (scope.Count == 0) return null;

        // Professionals based in the city (approved or registering) with an active service in this trade / this service.
        const string sql = """
            SELECT c.id AS Id, c.parent_id AS ParentId,
                   COALESCE(en.name, c.slug) AS NameEn, COALESCE(hi.name, en.name, c.slug) AS NameHi,
                   EXISTS (SELECT 1 FROM region_categories rc WHERE rc.region_id = @Id AND rc.category_id = c.id) AS Selected,
                   (SELECT count(DISTINCT ps.provider_id)
                    FROM provider_services ps
                    JOIN providers pr ON pr.id = ps.provider_id
                    JOIN categories s ON s.id = ps.category_id
                    WHERE pr.base_region_id = @Id AND pr.deleted_at IS NULL AND pr.status IN ('onboarding', 'approved')
                      AND ps.is_active AND (s.id = c.id OR s.parent_id = c.id)) AS Providers
            FROM categories c
            LEFT JOIN categories p ON p.id = c.parent_id
            LEFT JOIN category_translations en ON en.category_id = c.id AND en.locale = 'en'
            LEFT JOIN category_translations hi ON hi.category_id = c.id AND hi.locale = 'hi'
            WHERE c.is_active AND (p.id IS NULL OR p.is_active)
            ORDER BY c.parent_id NULLS FIRST, c.sort_order, c.slug
            """;
        var rows = await QueryAsync<RegionServiceRow>(sql, new { Id = cityId }, cancellationToken).ConfigureAwait(false);
        return new AdminRegionServices(cityId, scope[0],
            rows.Select(r => new AdminRegionService(r.Id, r.ParentId, r.NameEn, r.NameHi, r.Selected, r.Providers)).ToList());
    }

    private static readonly Dictionary<string, string> AuditColumns = new()
    {
        ["occurredAt"] = "a.occurred_at",
        ["action"] = "a.action",
    };

    private const string ProviderName = "COALESCE(NULLIF(p.business_name, ''), NULLIF(x.display_name, ''), x.phone_e164)";

    public async Task<PagedResult<AuditLogItem>> GetAuditLogAsync(string? entityType, ListQuery list, PageRequest page,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(list);
        ArgumentNullException.ThrowIfNull(page);
        var sql = $$"""
            SELECT a.id AS Id, a.occurred_at AS OccurredAt, a.actor_user_id AS ActorUserId, u.phone_e164 AS ActorPhone,
                   a.actor_role AS ActorRole, a.action AS Action, a.entity_type AS EntityType, a.entity_id AS EntityId,
                   CASE a.entity_type
                     WHEN 'user' THEN (SELECT COALESCE(NULLIF(x.display_name, ''), x.phone_e164) FROM users x WHERE x.id = a.entity_id)
                     WHEN 'provider' THEN (SELECT {{ProviderName}} FROM providers p JOIN users x ON x.id = p.user_id WHERE p.id = a.entity_id)
                     WHEN 'verification_application' THEN (
                       SELECT {{ProviderName}} FROM verification_applications v JOIN providers p ON p.id = v.provider_id
                       JOIN users x ON x.id = p.user_id WHERE v.id = a.entity_id)
                     WHEN 'verification_document' THEN (
                       SELECT {{ProviderName}} FROM verification_documents d JOIN verification_applications v ON v.id = d.application_id
                       JOIN providers p ON p.id = v.provider_id JOIN users x ON x.id = p.user_id WHERE d.id = a.entity_id)
                     WHEN 'portfolio_project' THEN (
                       SELECT {{ProviderName}} || ': ' || w.title FROM portfolio_projects w JOIN providers p ON p.id = w.provider_id
                       JOIN users x ON x.id = p.user_id WHERE w.id = a.entity_id)
                     WHEN 'booking' THEN (SELECT b.code FROM bookings b WHERE b.id = a.entity_id)
                     WHEN 'complaint' THEN (SELECT b.code FROM complaints c JOIN bookings b ON b.id = c.booking_id WHERE c.id = a.entity_id)
                     WHEN 'review' THEN (SELECT b.code FROM reviews r JOIN bookings b ON b.id = r.booking_id WHERE r.id = a.entity_id)
                     WHEN 'app_feedback' THEN (
                       SELECT COALESCE(NULLIF(x.display_name, ''), x.phone_e164) FROM app_feedback f JOIN users x ON x.id = f.user_id WHERE f.id = a.entity_id)
                     WHEN 'referral' THEN (
                       SELECT COALESCE(NULLIF(x.display_name, ''), x.phone_e164) FROM referrals f JOIN users x ON x.id = f.referred_id WHERE f.id = a.entity_id)
                     WHEN 'referral_reward' THEN (
                       SELECT COALESCE(NULLIF(x.display_name, ''), x.phone_e164) FROM referral_rewards f JOIN users x ON x.id = f.user_id WHERE f.id = a.entity_id)
                     WHEN 'category' THEN (SELECT n.name FROM category_translations n WHERE n.category_id = a.entity_id AND n.locale = 'en')
                     WHEN 'region' THEN (SELECT n.name FROM region_translations n WHERE n.region_id = a.entity_id AND n.locale = 'en')
                     WHEN 'evidence_type' THEN (SELECT n.name FROM evidence_type_translations n WHERE n.evidence_type_id = a.entity_id AND n.locale = 'en')
                     WHEN 'app_setting' THEN (SELECT n.label FROM app_setting_translations n WHERE n.setting_id = a.entity_id AND n.locale = 'en')
                     WHEN 'announcement' THEN (SELECT n.title_en FROM announcements n WHERE n.id = a.entity_id)
                     WHEN 'offer' THEN (SELECT n.name_en FROM offers n WHERE n.id = a.entity_id)
                     WHEN 'promo_link' THEN (SELECT n.name FROM promo_links n WHERE n.id = a.entity_id)
                     WHEN 'role' THEN COALESCE((SELECT n.name FROM roles n WHERE n.code = a.changes ->> 'code'), a.changes ->> 'code')
                     WHEN 'referral_rule' THEN (a.changes ->> 'referrerType') || ' → ' || (a.changes ->> 'referredType')
                   END AS EntityName,
                   a.changes::text AS Changes, count(*) OVER () AS Total
            FROM audit_log a
            LEFT JOIN users u ON u.id = a.actor_user_id
            WHERE (@EntityType IS NULL OR a.entity_type = @EntityType)
              AND (@Search::text IS NULL OR a.action ILIKE @Search OR a.entity_type ILIKE @Search OR a.entity_id::text ILIKE @Search
                   OR u.phone_e164 LIKE @Digits OR u.display_name ILIKE @Search
                   OR (a.entity_type = 'user' AND a.entity_id IN (
                         SELECT x.id FROM users x WHERE x.phone_e164 LIKE @Digits OR x.display_name ILIKE @Search))
                   OR (a.entity_type IN ('provider', 'verification_application') AND a.entity_id IN (
                         SELECT unnest(ARRAY[p.id, v.id]) FROM providers p JOIN users x ON x.id = p.user_id
                         LEFT JOIN verification_applications v ON v.provider_id = p.id
                         WHERE x.phone_e164 LIKE @Digits OR x.display_name ILIKE @Search OR p.business_name ILIKE @Search))
                   OR (a.entity_type IN ('booking', 'complaint', 'review') AND a.entity_id IN (
                         SELECT unnest(ARRAY[b.id, c.id, r.id]) FROM bookings b LEFT JOIN complaints c ON c.booking_id = b.id
                         LEFT JOIN reviews r ON r.booking_id = b.id WHERE b.code ILIKE @Search)))
            ORDER BY {{SqlSort.OrderBy(list.Sort, AuditColumns, "a.occurred_at DESC, a.id", "a.id")}}
            LIMIT @Take OFFSET @Skip
            """;
        var rows = await QueryAsync<AuditRow>(sql,
            new { EntityType = entityType, Search = SqlSort.Contains(list.Search), Digits = SqlSort.Digits(list.Search), Take = page.PageSize, page.Skip },
            cancellationToken)
            .ConfigureAwait(false);
        var items = rows.Select(r => new AuditLogItem(r.Id, DbTime.ToOffset(r.OccurredAt), r.ActorUserId, r.ActorPhone, r.ActorRole,
            r.Action, r.EntityType, r.EntityId, r.EntityName, r.Changes)).ToList();
        return new PagedResult<AuditLogItem>(items, page.Page, page.PageSize, rows.FirstOrDefault()?.Total ?? 0);
    }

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
        public long ApplicationsWaitingOverTwoDays { get; set; }
        public long ApprovedThisWeek { get; set; }
        public long RegisteringProviders { get; set; }
        public long SuspendedProviders { get; set; }
        public long FeesPending { get; set; }
        public long KitsToSend { get; set; }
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
        public string? EntityName { get; set; }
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
               (SELECT count(*) FROM providers p WHERE p.base_region_id = r.id AND p.deleted_at IS NULL AND p.status = 'onboarding') AS OtherProviders,
               r.service_scope AS ServiceScope,
               (SELECT count(DISTINCT COALESCE(c.parent_id, c.id)) FROM region_categories rc JOIN categories c ON c.id = rc.category_id
                WHERE rc.region_id = r.id) AS SelectedTrades
        FROM regions r
        LEFT JOIN region_translations en ON en.region_id = r.id AND en.locale = 'en'
        LEFT JOIN region_translations hi ON hi.region_id = r.id AND hi.locale = 'hi'
        """;

    public static AdminRegion Map(RegionRow r) =>
        new(r.Id, r.ParentId, r.Kind, r.Slug, r.NameEn, r.NameHi, r.HindiReviewed, r.Latitude, r.Longitude, r.OperatingStatus,
            r.ServiceRadiusKm, r.ApprovedProviders, r.OtherProviders, r.ServiceScope, r.SelectedTrades);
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
    public string ServiceScope { get; set; } = "all";
    public long SelectedTrades { get; set; }
}

internal sealed class RegionServiceRow
{
    public Guid Id { get; set; }
    public Guid? ParentId { get; set; }
    public string NameEn { get; set; } = "";
    public string NameHi { get; set; } = "";
    public bool Selected { get; set; }
    public long Providers { get; set; }
}

internal static class EvidenceTypeSql
{
    public const string Select = """
        SELECT e.id AS Id, e.code AS Code, e.category AS Category, e.is_required AS IsRequired, e.is_active AS IsActive,
               e.is_locked AS IsLocked, e.sort_order AS SortOrder,
               COALESCE(en.name, e.code) AS NameEn, COALESCE(hi.name, en.name, e.code) AS NameHi,
               en.help_text AS HelpEn, hi.help_text AS HelpHi, COALESCE(hi.is_reviewed, false) AS HindiReviewed,
               (SELECT count(*) FROM verification_documents d WHERE d.evidence_type_id = e.id) AS DocumentCount
        FROM evidence_types e
        LEFT JOIN evidence_type_translations en ON en.evidence_type_id = e.id AND en.locale = 'en'
        LEFT JOIN evidence_type_translations hi ON hi.evidence_type_id = e.id AND hi.locale = 'hi'
        """;

    public static AdminEvidenceType Map(EvidenceTypeRow r) =>
        new(r.Id, r.Code, r.Category, r.IsRequired, r.IsActive, r.IsLocked, r.SortOrder, r.NameEn, r.NameHi, r.HelpEn, r.HelpHi,
            r.HindiReviewed, r.DocumentCount);
}

internal sealed class EvidenceTypeRow
{
    public Guid Id { get; set; }
    public string Code { get; set; } = "";
    public string Category { get; set; } = "";
    public bool IsRequired { get; set; }
    public bool IsActive { get; set; }
    public bool IsLocked { get; set; }
    public int SortOrder { get; set; }
    public string NameEn { get; set; } = "";
    public string NameHi { get; set; } = "";
    public string? HelpEn { get; set; }
    public string? HelpHi { get; set; }
    public bool HindiReviewed { get; set; }
    public long DocumentCount { get; set; }
}

internal sealed class ProviderListRow
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Status { get; set; } = "";
    public bool IsAvailable { get; set; }
    public string? CityNameEn { get; set; }
    public string? CityNameHi { get; set; }
    public int ServiceCount { get; set; }
    public string? ApplicationStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public string? JoiningFeeStatus { get; set; }
    public string? WelcomeKitStatus { get; set; }
    public string AccountType { get; set; } = "individual";
    public string? TeamSizeBand { get; set; }
    public string? BusinessName { get; set; }
    public long Total { get; set; }
}

internal sealed class ProviderAccountRow
{
    public Guid ProviderId { get; set; }
    public Guid UserId { get; set; }
    public string Phone { get; set; } = "";
    public string UserStatus { get; set; } = "";
    public string? CityNameEn { get; set; }
    public string? CityNameHi { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    public DateTime? SuspendedAt { get; set; }
}

internal sealed class ProviderApplicationRow
{
    public Guid Id { get; set; }
    public string Status { get; set; } = "";
    public DateTime? SubmittedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? DecisionReason { get; set; }
}

internal sealed class JoiningFeeRow
{
    public string Status { get; set; } = "";
    public long? AmountPaise { get; set; }
    public string? Method { get; set; }
    public string? Reference { get; set; }
    public DateTime? ReceivedOn { get; set; }
    public string? Note { get; set; }
    public string? RecordedByName { get; set; }
    public DateTime RecordedAt { get; set; }
}

internal sealed class WelcomeKitRow
{
    public string Status { get; set; } = "";
    public DateTime SentOn { get; set; }
    public DateTime? DeliveredOn { get; set; }
    public string? Note { get; set; }
    public string? UpdatedByName { get; set; }
    public DateTime UpdatedAt { get; set; }
}

internal sealed class AccountTypeRequestRow
{
    public Guid Id { get; set; }
    public Guid ProviderId { get; set; }
    public string ProviderName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string CurrentType { get; set; } = "";
    public string? CurrentBusinessName { get; set; }
    public string? CurrentTeamSizeBand { get; set; }
    public string RequestedType { get; set; } = "";
    public string? BusinessName { get; set; }
    public string? TeamSizeBand { get; set; }
    public string? Note { get; set; }
    public string Status { get; set; } = "";
    public string? DecisionReason { get; set; }
    public string? DecidedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public long Total { get; set; }
}

internal sealed class VisitFeeRequestRow
{
    public Guid Id { get; set; }
    public Guid ProviderId { get; set; }
    public string ProviderName { get; set; } = "";
    public string? BusinessName { get; set; }
    public string Phone { get; set; } = "";
    public long? CurrentVisitFeePaise { get; set; }
    public long? CurrentWaivedAbovePaise { get; set; }
    public long? FromVisitFeePaise { get; set; }
    public long? FromWaivedAbovePaise { get; set; }
    public long? VisitFeePaise { get; set; }
    public long? WaivedAbovePaise { get; set; }
    public string Reason { get; set; } = "";
    public string Status { get; set; } = "";
    public string? DecisionReason { get; set; }
    public string? DecidedByName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
    public long Total { get; set; }
}
