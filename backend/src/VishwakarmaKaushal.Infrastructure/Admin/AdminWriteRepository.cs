using Dapper;
using VishwakarmaKaushal.Application.Admin;
using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Infrastructure.Persistence;

namespace VishwakarmaKaushal.Infrastructure.Admin;

public sealed class AdminWriteRepository(DbSession session) : IAdminWriteRepository
{
    public async Task<IReadOnlyList<string>> FindExistingRolesAsync(IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken) =>
        await QueryAsync<string>("SELECT code FROM roles WHERE code = ANY(@Codes)", new { Codes = roleCodes.ToArray() }, cancellationToken)
            .ConfigureAwait(false);

    public async Task<IReadOnlyList<string>> FindExistingPermissionsAsync(IReadOnlyCollection<string> permissionCodes, CancellationToken cancellationToken) =>
        await QueryAsync<string>("SELECT code FROM permissions WHERE code = ANY(@Codes)", new { Codes = permissionCodes.ToArray() }, cancellationToken)
            .ConfigureAwait(false);

    public async Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM users WHERE id = @Id AND status <> 'deleted')", new { Id = userId }, cancellationToken)
            .ConfigureAwait(false))[0];

    public Task SetUserRolesAsync(Guid userId, IReadOnlyCollection<string> roleCodes, Guid grantedBy, CancellationToken cancellationToken) =>
        ExecuteAsync("""
            DELETE FROM user_roles WHERE user_id = @UserId AND role_code <> ALL(@Roles);
            INSERT INTO user_roles (user_id, role_code, granted_by)
            SELECT @UserId, code, @GrantedBy FROM unnest(@Roles) AS code
            ON CONFLICT (user_id, role_code) DO NOTHING;
            """, new { UserId = userId, Roles = roleCodes.ToArray(), GrantedBy = grantedBy }, cancellationToken);

    public async Task<bool> LockOtherSuperAdminExistsAsync(Guid userId, CancellationToken cancellationToken)
    {
        // Two statements: the check must start after the lock is held to see what the previous holder committed.
        await ExecuteAsync("SELECT 1 FROM roles WHERE code = @Code FOR UPDATE", new { Code = Roles.SuperAdmin }, cancellationToken).ConfigureAwait(false);
        return (await QueryAsync<bool>("""
            SELECT EXISTS (
              SELECT 1 FROM user_roles ur JOIN users u ON u.id = ur.user_id
              WHERE ur.role_code = @Code AND ur.user_id <> @UserId AND u.status = 'active')
            """, new { Code = Roles.SuperAdmin, UserId = userId }, cancellationToken).ConfigureAwait(false))[0];
    }

    public Task SetUserStatusAsync(Guid userId, string status, CancellationToken cancellationToken) =>
        ExecuteAsync("UPDATE users SET status = @Status WHERE id = @Id AND status <> 'deleted'", new { Id = userId, Status = status }, cancellationToken);

    public async Task<RoleDto?> GetRoleAsync(string code, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<RoleRow>("""
            SELECT r.code AS Code, r.name AS Name, r.description AS Description, r.is_system AS IsSystem,
                   COALESCE(array_agg(rp.permission_code) FILTER (WHERE rp.permission_code IS NOT NULL), '{}') AS Permissions,
                   (SELECT count(*) FROM user_roles ur WHERE ur.role_code = r.code) AS UserCount
            FROM roles r LEFT JOIN role_permissions rp ON rp.role_code = r.code
            WHERE r.code = @Code
            GROUP BY r.code
            """, new { Code = code }, cancellationToken).ConfigureAwait(false);
        var r = rows.FirstOrDefault();
        return r is null ? null : new RoleDto(r.Code, r.Name, r.Description, r.IsSystem, r.Permissions, r.UserCount);
    }

    public Task CreateRoleAsync(string code, string name, string? description, CancellationToken cancellationToken) =>
        ExecuteAsync("INSERT INTO roles (code, name, description, is_system) VALUES (@Code, @Name, @Description, false)",
            new { Code = code, Name = name, Description = description }, cancellationToken);

    public Task SetRolePermissionsAsync(string code, IReadOnlyCollection<string> permissionCodes, CancellationToken cancellationToken) =>
        ExecuteAsync("""
            DELETE FROM role_permissions WHERE role_code = @Code AND permission_code <> ALL(@Permissions);
            INSERT INTO role_permissions (role_code, permission_code)
            SELECT @Code, p FROM unnest(@Permissions) AS p
            ON CONFLICT DO NOTHING;
            """, new { Code = code, Permissions = permissionCodes.ToArray() }, cancellationToken);

    public Task DeleteRoleAsync(string code, CancellationToken cancellationToken) =>
        ExecuteAsync("DELETE FROM roles WHERE code = @Code AND NOT is_system", new { Code = code }, cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetUserIdsWithRoleAsync(string code, CancellationToken cancellationToken) =>
        await QueryAsync<Guid>("SELECT user_id FROM user_roles WHERE role_code = @Code", new { Code = code }, cancellationToken).ConfigureAwait(false);

    public async Task<(string Status, Guid UserId)?> GetProviderStatusAsync(Guid providerId, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<ProviderStatusRow>(
            "SELECT status AS Status, user_id AS UserId FROM providers WHERE id = @Id AND deleted_at IS NULL", new { Id = providerId }, cancellationToken)
            .ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].Status, rows[0].UserId);
    }

    public Task SuspendProviderAsync(Guid providerId, string reason, DateTimeOffset now, CancellationToken cancellationToken) =>
        ExecuteAsync("""
            UPDATE providers SET status = 'suspended', suspended_at = @Now, suspension_reason = @Reason, version = version + 1
            WHERE id = @Id AND status = 'approved'
            """, new { Id = providerId, Reason = reason, Now = now }, cancellationToken);

    public async Task<bool> HasPmVishwakarmaCertificateAsync(Guid providerId, CancellationToken cancellationToken) =>
        (await QueryAsync<bool>("""
            SELECT EXISTS (
              SELECT 1 FROM verification_documents d
              JOIN verification_applications a ON a.id = d.application_id
              JOIN evidence_types e ON e.id = d.evidence_type_id
              WHERE a.provider_id = @Id AND e.code = 'pm_vishwakarma_certificate' AND d.removed_at IS NULL)
            """, new { Id = providerId }, cancellationToken).ConfigureAwait(false))[0];

    public Task SetPmVishwakarmaAsync(Guid providerId, Guid? adminId, DateTimeOffset? verifiedAt, CancellationToken cancellationToken) =>
        ExecuteAsync("""
            UPDATE providers SET pm_vishwakarma_verified_at = @At, pm_vishwakarma_verified_by = @AdminId, version = version + 1
            WHERE id = @Id
            """, new { Id = providerId, AdminId = adminId, At = verifiedAt }, cancellationToken);

    public async Task<(string AccountType, string? BusinessName, string? TeamSizeBand)?> GetAccountTypeAsync(Guid providerId,
        CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<AccountTypeRow>("""
            SELECT account_type AS AccountType, business_name AS BusinessName, team_size_band AS TeamSizeBand
            FROM providers WHERE id = @Id AND deleted_at IS NULL
            """, new { Id = providerId }, cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].AccountType, rows[0].BusinessName, rows[0].TeamSizeBand);
    }

    public Task ChangeAccountTypeAsync(Guid providerId, string accountType, string? businessName, string? teamSizeBand, DateTimeOffset now,
        CancellationToken cancellationToken) =>
        ExecuteAsync("""
            UPDATE providers SET account_type = @Type, team_size_band = @Band, business_name = COALESCE(@Name, business_name),
                   business_terms_accepted_at = CASE WHEN @Type = 'business' THEN @Now END, version = version + 1
            WHERE id = @Id;
            UPDATE bookings SET start_code = NULL, start_attempts = 0
            WHERE provider_id = @Id AND status = 'confirmed' AND start_code IS NOT NULL AND @Type = 'individual';
            """, new { Id = providerId, Type = accountType, Name = businessName, Band = teamSizeBand, Now = now }, cancellationToken);

    public async Task<AccountTypeRequestState?> LockAccountTypeRequestAsync(Guid requestId, CancellationToken cancellationToken) =>
        (await QueryAsync<RequestStateRow>("""
            SELECT r.id AS Id, r.provider_id AS ProviderId, p.user_id AS ProviderUserId, r.requested_type AS RequestedType,
                   r.business_name AS BusinessName, r.team_size_band AS TeamSizeBand, r.status AS Status
            FROM account_type_requests r JOIN providers p ON p.id = r.provider_id
            WHERE r.id = @Id
            FOR UPDATE OF r
            """, new { Id = requestId }, cancellationToken).ConfigureAwait(false))
        .Select(r => new AccountTypeRequestState(r.Id, r.ProviderId, r.ProviderUserId, r.RequestedType, r.BusinessName, r.TeamSizeBand, r.Status))
        .FirstOrDefault();

    public Task DecideAccountTypeRequestAsync(Guid requestId, bool approved, Guid adminId, string? reason, DateTimeOffset now,
        CancellationToken cancellationToken) =>
        ExecuteAsync("""
            UPDATE account_type_requests SET status = @Status, decided_by = @AdminId, decided_at = @Now, decision_reason = @Reason
            WHERE id = @Id AND status = 'pending'
            """, new { Id = requestId, Status = approved ? "approved" : "rejected", AdminId = adminId, Reason = reason, Now = now },
            cancellationToken);

    public async Task<(long? VisitFeePaise, long? WaivedAbovePaise, bool RequestWaiting, Guid UserId)?> LockVisitFeeAsync(Guid providerId,
        CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<VisitFeeRow>("""
            SELECT p.visit_fee_paise AS VisitFeePaise, p.visit_fee_waived_above_paise AS WaivedAbovePaise, p.user_id AS UserId,
                   EXISTS (SELECT 1 FROM visit_fee_requests r WHERE r.provider_id = p.id AND r.status = 'pending') AS RequestWaiting
            FROM providers p WHERE p.id = @Id AND p.deleted_at IS NULL
            FOR UPDATE OF p
            """, new { Id = providerId }, cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : (rows[0].VisitFeePaise, rows[0].WaivedAbovePaise, rows[0].RequestWaiting, rows[0].UserId);
    }

    public Task SetVisitFeeAsync(Guid providerId, long? visitFeePaise, long? waivedAbovePaise, CancellationToken cancellationToken) =>
        ExecuteAsync("UPDATE providers SET visit_fee_paise = @Fee, visit_fee_waived_above_paise = @Waiver WHERE id = @Id",
            new { Id = providerId, Fee = visitFeePaise, Waiver = waivedAbovePaise }, cancellationToken);

    private sealed class VisitFeeRow
    {
        public long? VisitFeePaise { get; set; }
        public long? WaivedAbovePaise { get; set; }
        public Guid UserId { get; set; }
        public bool RequestWaiting { get; set; }
    }

    public async Task<VisitFeeRequestState?> LockVisitFeeRequestAsync(Guid requestId, CancellationToken cancellationToken) =>
        (await QueryAsync<VisitFeeStateRow>("""
            SELECT r.id AS Id, r.provider_id AS ProviderId, p.user_id AS ProviderUserId, r.visit_fee_paise AS VisitFeePaise,
                   r.waived_above_paise AS WaivedAbovePaise, r.status AS Status, p.visit_fee_paise AS CurrentVisitFeePaise,
                   p.visit_fee_waived_above_paise AS CurrentWaivedAbovePaise
            FROM visit_fee_requests r JOIN providers p ON p.id = r.provider_id
            WHERE r.id = @Id
            FOR UPDATE OF r, p
            """, new { Id = requestId }, cancellationToken).ConfigureAwait(false))
        .Select(r => new VisitFeeRequestState(r.Id, r.ProviderId, r.ProviderUserId, r.VisitFeePaise, r.WaivedAbovePaise, r.Status,
            r.CurrentVisitFeePaise, r.CurrentWaivedAbovePaise))
        .FirstOrDefault();

    public async Task DecideVisitFeeRequestAsync(VisitFeeRequestState request, bool approved, Guid adminId, string? reason, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (approved)
        {
            await ExecuteAsync("UPDATE providers SET visit_fee_paise = @Fee, visit_fee_waived_above_paise = @Waiver WHERE id = @Id",
                new { Id = request.ProviderId, Fee = request.VisitFeePaise, Waiver = request.WaivedAbovePaise }, cancellationToken)
                .ConfigureAwait(false);
        }

        await ExecuteAsync("""
            UPDATE visit_fee_requests SET status = @Status, decided_by = @AdminId, decided_at = @Now, decision_reason = @Reason
            WHERE id = @Id AND status = 'pending'
            """, new { request.Id, Status = approved ? "approved" : "rejected", AdminId = adminId, Reason = reason, Now = now },
            cancellationToken).ConfigureAwait(false);
    }

    private sealed class VisitFeeStateRow
    {
        public Guid Id { get; set; }
        public Guid ProviderId { get; set; }
        public Guid ProviderUserId { get; set; }
        public long? VisitFeePaise { get; set; }
        public long? WaivedAbovePaise { get; set; }
        public string Status { get; set; } = "";
        public long? CurrentVisitFeePaise { get; set; }
        public long? CurrentWaivedAbovePaise { get; set; }
    }

    private sealed class RequestStateRow
    {
        public Guid Id { get; set; }
        public Guid ProviderId { get; set; }
        public Guid ProviderUserId { get; set; }
        public string RequestedType { get; set; } = "";
        public string? BusinessName { get; set; }
        public string? TeamSizeBand { get; set; }
        public string Status { get; set; } = "";
    }

    private sealed class AccountTypeRow
    {
        public string AccountType { get; set; } = "";
        public string? BusinessName { get; set; }
        public string? TeamSizeBand { get; set; }
    }

    public Task ReactivateProviderAsync(Guid providerId, CancellationToken cancellationToken) =>
        ExecuteAsync("""
            UPDATE providers SET status = 'approved', suspended_at = NULL, suspension_reason = NULL, version = version + 1
            WHERE id = @Id AND status = 'suspended'
            """, new { Id = providerId }, cancellationToken);

    public Task UpsertJoiningFeeAsync(Guid providerId, JoiningFeeInput fee, Guid recordedBy, DateTimeOffset now, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(fee);
        return ExecuteAsync("""
            INSERT INTO provider_joining_fees (provider_id, status, amount_paise, method, reference, received_on, note, recorded_by, recorded_at)
            VALUES (@ProviderId, @Status, @AmountPaise, @Method, @Reference, @ReceivedOn::date, @Note, @RecordedBy, @Now)
            ON CONFLICT (provider_id) DO UPDATE SET
              status = EXCLUDED.status, amount_paise = EXCLUDED.amount_paise, method = EXCLUDED.method, reference = EXCLUDED.reference,
              received_on = EXCLUDED.received_on, note = EXCLUDED.note, recorded_by = EXCLUDED.recorded_by, recorded_at = EXCLUDED.recorded_at
            """, new
        {
            ProviderId = providerId,
            fee.Status,
            fee.AmountPaise,
            fee.Method,
            fee.Reference,
            ReceivedOn = fee.ReceivedOn?.ToDateTime(TimeOnly.MinValue),
            fee.Note,
            RecordedBy = recordedBy,
            Now = now,
        }, cancellationToken);
    }

    public Task DeleteJoiningFeeAsync(Guid providerId, CancellationToken cancellationToken) =>
        ExecuteAsync("DELETE FROM provider_joining_fees WHERE provider_id = @Id", new { Id = providerId }, cancellationToken);

    public Task UpsertWelcomeKitAsync(Guid providerId, WelcomeKitInput kit, Guid updatedBy, DateTimeOffset now, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(kit);
        return ExecuteAsync("""
            INSERT INTO provider_welcome_kits (provider_id, status, sent_on, delivered_on, note, updated_by, updated_at)
            VALUES (@ProviderId, @Status, @SentOn::date, @DeliveredOn::date, @Note, @UpdatedBy, @Now)
            ON CONFLICT (provider_id) DO UPDATE SET
              status = EXCLUDED.status, sent_on = EXCLUDED.sent_on, delivered_on = EXCLUDED.delivered_on, note = EXCLUDED.note,
              updated_by = EXCLUDED.updated_by, updated_at = EXCLUDED.updated_at
            """, new
        {
            ProviderId = providerId,
            kit.Status,
            SentOn = kit.SentOn?.ToDateTime(TimeOnly.MinValue),
            DeliveredOn = kit.DeliveredOn?.ToDateTime(TimeOnly.MinValue),
            kit.Note,
            UpdatedBy = updatedBy,
            Now = now,
        }, cancellationToken);
    }

    public Task DeleteWelcomeKitAsync(Guid providerId, CancellationToken cancellationToken) =>
        ExecuteAsync("DELETE FROM provider_welcome_kits WHERE provider_id = @Id", new { Id = providerId }, cancellationToken);

    public async Task<AdminEvidenceType?> GetEvidenceTypeAsync(Guid id, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<EvidenceTypeRow>(EvidenceTypeSql.Select + " WHERE e.id = @Id", new { Id = id }, cancellationToken)
            .ConfigureAwait(false);
        return rows.Count == 0 ? null : EvidenceTypeSql.Map(rows[0]);
    }

    public async Task<bool> EvidenceTypeCodeExistsAsync(string code, CancellationToken cancellationToken) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM evidence_types WHERE code = @Code)", new { Code = code }, cancellationToken)
            .ConfigureAwait(false))[0];

    public Task CreateEvidenceTypeAsync(AdminEvidenceType type, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(type);
        return ExecuteAsync("""
            INSERT INTO evidence_types (id, code, category, is_required, is_active, sort_order)
            VALUES (@Id, @Code, @Category, @IsRequired, @IsActive, @SortOrder);
            INSERT INTO evidence_type_translations (evidence_type_id, locale, name, help_text, is_reviewed)
            VALUES (@Id, 'en', @NameEn, @HelpEn, true), (@Id, 'hi', @NameHi, @HelpHi, @HindiReviewed);
            """, type, cancellationToken);
    }

    public Task UpdateEvidenceTypeAsync(AdminEvidenceType type, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(type);
        return ExecuteAsync("""
            UPDATE evidence_types SET category = @Category, is_required = @IsRequired, is_active = @IsActive, sort_order = @SortOrder
            WHERE id = @Id;
            INSERT INTO evidence_type_translations (evidence_type_id, locale, name, help_text, is_reviewed)
            VALUES (@Id, 'en', @NameEn, @HelpEn, true), (@Id, 'hi', @NameHi, @HelpHi, @HindiReviewed)
            ON CONFLICT (evidence_type_id, locale) DO UPDATE SET
              name = EXCLUDED.name, help_text = EXCLUDED.help_text, is_reviewed = EXCLUDED.is_reviewed;
            """, type, cancellationToken);
    }

    public async Task<AdminRegion?> GetRegionAsync(Guid id, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<RegionRow>(RegionSql.Select + " WHERE r.id = @Id", new { Id = id }, cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : RegionSql.Map(rows[0]);
    }

    public async Task<bool> StateExistsAsync(Guid id, CancellationToken cancellationToken) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM regions WHERE id = @Id AND kind = 'state')", new { Id = id }, cancellationToken)
            .ConfigureAwait(false))[0];

    public async Task<bool> CitySlugExistsAsync(Guid stateId, string slug, CancellationToken cancellationToken) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM regions WHERE parent_id = @StateId AND slug = @Slug)",
            new { StateId = stateId, Slug = slug }, cancellationToken).ConfigureAwait(false))[0];

    public Task CreateCityAsync(AdminRegion city, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(city);
        return ExecuteAsync("""
            INSERT INTO regions (id, parent_id, kind, slug, center, operating_status, service_radius_km)
            VALUES (@Id, @ParentId, 'city', @Slug, ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography,
                    @OperatingStatus, @ServiceRadiusKm);
            INSERT INTO region_translations (region_id, locale, name, is_reviewed)
            VALUES (@Id, 'en', @NameEn, true), (@Id, 'hi', @NameHi, @HindiReviewed);
            """, new
        {
            city.Id,
            city.ParentId,
            city.Slug,
            city.Latitude,
            city.Longitude,
            city.OperatingStatus,
            ServiceRadiusKm = (short)city.ServiceRadiusKm,
            city.NameEn,
            city.NameHi,
            city.HindiReviewed,
        }, cancellationToken);
    }

    public Task UpdateCityAsync(AdminRegion city, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(city);
        return ExecuteAsync("""
            UPDATE regions
            SET center = ST_SetSRID(ST_MakePoint(@Longitude, @Latitude), 4326)::geography, service_radius_km = @ServiceRadiusKm
            WHERE id = @Id;
            INSERT INTO region_translations (region_id, locale, name, is_reviewed)
            VALUES (@Id, 'en', @NameEn, true), (@Id, 'hi', @NameHi, @HindiReviewed)
            ON CONFLICT (region_id, locale) DO UPDATE SET name = EXCLUDED.name, is_reviewed = EXCLUDED.is_reviewed;
            """, new
        {
            city.Id,
            city.Latitude,
            city.Longitude,
            ServiceRadiusKm = (short)city.ServiceRadiusKm,
            city.NameEn,
            city.NameHi,
            city.HindiReviewed,
        }, cancellationToken);
    }

    public Task SetCityStatusAsync(Guid id, string status, CancellationToken cancellationToken) =>
        ExecuteAsync("UPDATE regions SET operating_status = @Status WHERE id = @Id AND kind = 'city'", new { Id = id, Status = status }, cancellationToken);

    public async Task<IReadOnlyList<Guid>> GetRegionCategoryIdsAsync(Guid cityId, CancellationToken cancellationToken) =>
        await QueryAsync<Guid>("SELECT category_id FROM region_categories WHERE region_id = @Id", new { Id = cityId }, cancellationToken)
            .ConfigureAwait(false);

    public async Task<IReadOnlyList<CategoryRef>> FindActiveCategoriesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        (await QueryAsync<CategoryRefRow>("""
            SELECT c.id AS Id, c.parent_id AS ParentId
            FROM categories c LEFT JOIN categories p ON p.id = c.parent_id
            WHERE c.id = ANY(@Ids) AND c.is_active AND (p.id IS NULL OR p.is_active)
            """, new { Ids = ids.ToArray() }, cancellationToken).ConfigureAwait(false))
        .Select(r => new CategoryRef(r.Id, r.ParentId)).ToList();

    public Task SetRegionServicesAsync(Guid cityId, string scope, IReadOnlyCollection<Guid> categoryIds, CancellationToken cancellationToken) =>
        ExecuteAsync("""
            UPDATE regions SET service_scope = @Scope WHERE id = @Id AND kind = 'city';
            DELETE FROM region_categories WHERE region_id = @Id AND category_id <> ALL(@Ids);
            INSERT INTO region_categories (region_id, category_id)
            SELECT @Id, unnest(@Ids)
            ON CONFLICT DO NOTHING;
            """, new { Id = cityId, Scope = scope, Ids = categoryIds.ToArray() }, cancellationToken);

    public async Task<AdminCategory?> GetCategoryAsync(Guid id, CancellationToken cancellationToken)
    {
        var rows = await QueryAsync<CategoryRow>(CategorySql.Select + " WHERE c.id = @Id", new { Id = id }, cancellationToken).ConfigureAwait(false);
        return rows.Count == 0 ? null : CategorySql.Map(rows[0]);
    }

    public async Task<bool> CategorySlugExistsAsync(string slug, CancellationToken cancellationToken) =>
        (await QueryAsync<bool>("SELECT EXISTS (SELECT 1 FROM categories WHERE slug = @Slug)", new { Slug = slug }, cancellationToken)
            .ConfigureAwait(false))[0];

    public Task CreateCategoryAsync(AdminCategory category, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(category);
        return ExecuteAsync("""
            INSERT INTO categories (id, parent_id, slug, icon, sort_order, is_active)
            VALUES (@Id, @ParentId, @Slug, @Icon, @SortOrder, @IsActive);
            INSERT INTO category_translations (category_id, locale, name, is_reviewed)
            VALUES (@Id, 'en', @NameEn, true), (@Id, 'hi', @NameHi, @HindiReviewed);
            """, category, cancellationToken);
    }

    public Task UpdateCategoryAsync(AdminCategory category, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(category);
        return ExecuteAsync("""
            UPDATE categories SET icon = @Icon, sort_order = @SortOrder, is_active = @IsActive WHERE id = @Id;
            INSERT INTO category_translations (category_id, locale, name, is_reviewed)
            VALUES (@Id, 'en', @NameEn, true), (@Id, 'hi', @NameHi, @HindiReviewed)
            ON CONFLICT (category_id, locale) DO UPDATE SET name = EXCLUDED.name, is_reviewed = EXCLUDED.is_reviewed;
            """, category, cancellationToken);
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

    private sealed class RoleRow
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Description { get; set; }
        public bool IsSystem { get; set; }
        public string[] Permissions { get; set; } = [];
        public long UserCount { get; set; }
    }

    private sealed class CategoryRefRow
    {
        public Guid Id { get; set; }
        public Guid? ParentId { get; set; }
    }

    private sealed class ProviderStatusRow
    {
        public string Status { get; set; } = "";
        public Guid UserId { get; set; }
    }
}
