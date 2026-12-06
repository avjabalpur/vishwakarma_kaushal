using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Admin;

/// <summary>Read-only admin queries. Authorization (permissions) is enforced on the endpoints.</summary>
public sealed class AdminQueries(IAdminReadRepository repository)
{
    public Task<AdminStats> GetStatsAsync(CancellationToken ct) => repository.GetStatsAsync(ct);

    public Task<PagedResult<AdminUserListItem>> GetUsersAsync(string? search, string? role, string? status, PageRequest page, CancellationToken ct) =>
        repository.GetUsersAsync(Clean(search), Clean(role), Clean(status), page, ct);

    public async Task<Result<AdminUserDetail>> GetUserAsync(Guid userId, CancellationToken ct) =>
        await repository.GetUserAsync(userId, ct).ConfigureAwait(false) is { } user ? user : AdminErrors.UserNotFound;

    public Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct) => repository.GetRolesAsync(ct);

    public Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken ct) => repository.GetPermissionsAsync(ct);

    public Task<IReadOnlyList<AdminCategory>> GetCategoriesAsync(CancellationToken ct) => repository.GetCategoriesAsync(ct);

    public Task<IReadOnlyList<AdminRegion>> GetRegionsAsync(CancellationToken ct) => repository.GetRegionsAsync(ct);

    public Task<PagedResult<AuditLogItem>> GetAuditLogAsync(string? entityType, PageRequest page, CancellationToken ct) =>
        repository.GetAuditLogAsync(Clean(entityType), page, ct);

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim()[..Math.Min(value.Trim().Length, 80)];
}
