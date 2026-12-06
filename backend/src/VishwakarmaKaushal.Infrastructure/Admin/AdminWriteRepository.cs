using Dapper;
using VishwakarmaKaushal.Application.Admin;
using VishwakarmaKaushal.Application.Admin.Abstractions;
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
}
