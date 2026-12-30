using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Admin;

/// <summary>Read-only admin queries. Authorization (permissions) is enforced on the endpoints.</summary>
public sealed class AdminQueries(IAdminReadRepository repository, IProviderRepository providers, IAppSettings settings)
{
    /// <summary>Counts for the dashboard, including follow-ups that only matter when the joining fee / welcome kit are on.</summary>
    public async Task<AdminStats> GetStatsAsync(CancellationToken ct)
    {
        var stats = await repository.GetStatsAsync(ct).ConfigureAwait(false);
        return stats with
        {
            JoiningFeeEnabled = await settings.GetBooleanAsync(AppSettingKeys.ProviderJoiningFeeEnabled, ct).ConfigureAwait(false),
            WelcomeKitEnabled = await settings.GetBooleanAsync(AppSettingKeys.ProviderWelcomeKitEnabled, ct).ConfigureAwait(false),
            TopCities = await repository.GetTopCitiesAsync(5, ct).ConfigureAwait(false),
        };
    }

    /// <summary>Account type requests; status: pending (default), approved, rejected or withdrawn.</summary>
    public Task<PagedResult<AdminAccountTypeRequest>> GetAccountTypeRequestsAsync(string? status, ListQuery list, PageRequest page,
        CancellationToken ct) =>
        repository.GetAccountTypeRequestsAsync(Clean(status), list, page, ct);

    /// <summary>Visit charge requests; status: pending (default), approved, rejected or withdrawn.</summary>
    public Task<PagedResult<AdminVisitFeeRequest>> GetVisitFeeRequestsAsync(string? status, ListQuery list, PageRequest page,
        CancellationToken ct) =>
        repository.GetVisitFeeRequestsAsync(Clean(status), list, page, ct);

    public Task<PagedResult<AdminProviderListItem>> GetProvidersAsync(AdminProviderFilter filter, ListQuery list, PageRequest page,
        CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(filter);
        return repository.GetProvidersAsync(filter with { Status = Clean(filter.Status), FollowUp = Clean(filter.FollowUp) }, list, page, ct);
    }

    /// <summary>Everything an admin needs about one professional: account, profile, services, applications, fee and kit.</summary>
    public async Task<Result<AdminProviderDetail>> GetProviderAsync(Guid providerId, CancellationToken ct)
    {
        var account = await repository.GetProviderAccountAsync(providerId, ct).ConfigureAwait(false);
        var profile = account is null ? null : await providers.GetProfileAsync(providerId, ct).ConfigureAwait(false);
        if (account is null || profile is null) return AdminErrors.ProviderNotFound;

        return new AdminProviderDetail(
            account,
            profile,
            await providers.GetServicesAsync(providerId, ct).ConfigureAwait(false),
            await repository.GetProviderApplicationsAsync(providerId, ct).ConfigureAwait(false),
            await repository.GetJoiningFeeAsync(providerId, ct).ConfigureAwait(false),
            await repository.GetWelcomeKitAsync(providerId, ct).ConfigureAwait(false),
            await settings.GetBooleanAsync(AppSettingKeys.ProviderJoiningFeeEnabled, ct).ConfigureAwait(false),
            await settings.GetBooleanAsync(AppSettingKeys.ProviderWelcomeKitEnabled, ct).ConfigureAwait(false),
            await repository.GetPmVishwakarmaAsync(providerId, ct).ConfigureAwait(false));
    }

    public Task<IReadOnlyList<AdminEvidenceType>> GetEvidenceTypesAsync(CancellationToken ct) => repository.GetEvidenceTypesAsync(ct);

    public Task<PagedResult<AdminUserListItem>> GetUsersAsync(string? role, string? status, ListQuery list, PageRequest page,
        CancellationToken ct) =>
        repository.GetUsersAsync(Clean(role), Clean(status), list, page, ct);

    public async Task<Result<AdminUserDetail>> GetUserAsync(Guid userId, CancellationToken ct) =>
        await repository.GetUserAsync(userId, ct).ConfigureAwait(false) is { } user ? user : AdminErrors.UserNotFound;

    public Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct) => repository.GetRolesAsync(ct);

    public Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken ct) => repository.GetPermissionsAsync(ct);

    public Task<IReadOnlyList<AdminCategory>> GetCategoriesAsync(CancellationToken ct) => repository.GetCategoriesAsync(ct);

    public Task<IReadOnlyList<AdminRegion>> GetRegionsAsync(CancellationToken ct) => repository.GetRegionsAsync(ct);

    public async Task<Result<AdminRegionServices>> GetRegionServicesAsync(Guid cityId, CancellationToken ct) =>
        await repository.GetRegionServicesAsync(cityId, ct).ConfigureAwait(false) is { } services ? services : AdminErrors.RegionNotFound;

    public Task<PagedResult<AuditLogItem>> GetAuditLogAsync(string? entityType, ListQuery list, PageRequest page, CancellationToken ct) =>
        repository.GetAuditLogAsync(Clean(entityType), list, page, ct);

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim()[..Math.Min(value.Trim().Length, 80)];
}
