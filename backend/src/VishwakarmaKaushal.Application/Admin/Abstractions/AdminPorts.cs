using VishwakarmaKaushal.Application.Common;

namespace VishwakarmaKaushal.Application.Admin.Abstractions;

/// <summary>Read models for the admin panel (Dapper queries in Infrastructure).</summary>
public interface IAdminReadRepository
{
    Task<AdminStats> GetStatsAsync(CancellationToken cancellationToken);

    Task<PagedResult<AdminUserListItem>> GetUsersAsync(string? search, string? role, string? status, PageRequest page, CancellationToken cancellationToken);

    Task<AdminUserDetail?> GetUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminCategory>> GetCategoriesAsync(CancellationToken cancellationToken);

    /// <summary>States and cities (not districts or localities), with operating status and provider counts.</summary>
    Task<IReadOnlyList<AdminRegion>> GetRegionsAsync(CancellationToken cancellationToken);

    Task<PagedResult<AuditLogItem>> GetAuditLogAsync(string? entityType, PageRequest page, CancellationToken cancellationToken);
}

/// <summary>Changes made from the admin panel.</summary>
public interface IAdminWriteRepository
{
    Task<IReadOnlyList<string>> FindExistingRolesAsync(IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> FindExistingPermissionsAsync(IReadOnlyCollection<string> permissionCodes, CancellationToken cancellationToken);

    Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken);

    Task SetUserRolesAsync(Guid userId, IReadOnlyCollection<string> roleCodes, Guid grantedBy, CancellationToken cancellationToken);

    Task SetUserStatusAsync(Guid userId, string status, CancellationToken cancellationToken);

    Task<RoleDto?> GetRoleAsync(string code, CancellationToken cancellationToken);

    Task CreateRoleAsync(string code, string name, string? description, CancellationToken cancellationToken);

    Task SetRolePermissionsAsync(string code, IReadOnlyCollection<string> permissionCodes, CancellationToken cancellationToken);

    Task DeleteRoleAsync(string code, CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> GetUserIdsWithRoleAsync(string code, CancellationToken cancellationToken);

    Task<AdminCategory?> GetCategoryAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> CategorySlugExistsAsync(string slug, CancellationToken cancellationToken);

    Task CreateCategoryAsync(AdminCategory category, CancellationToken cancellationToken);

    Task UpdateCategoryAsync(AdminCategory category, CancellationToken cancellationToken);

    Task<AdminRegion?> GetRegionAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> StateExistsAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> CitySlugExistsAsync(Guid stateId, string slug, CancellationToken cancellationToken);

    Task CreateCityAsync(AdminRegion city, CancellationToken cancellationToken);

    Task UpdateCityAsync(AdminRegion city, CancellationToken cancellationToken);

    Task SetCityStatusAsync(Guid id, string status, CancellationToken cancellationToken);
}
