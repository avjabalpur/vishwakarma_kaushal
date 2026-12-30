using VishwakarmaKaushal.Application.Common;

namespace VishwakarmaKaushal.Application.Admin.Abstractions;

/// <summary>Read models for the admin panel (Dapper queries in Infrastructure).</summary>
public interface IAdminReadRepository
{
    Task<AdminStats> GetStatsAsync(CancellationToken cancellationToken);

    Task<PagedResult<AdminUserListItem>> GetUsersAsync(string? role, string? status, ListQuery list, PageRequest page, CancellationToken cancellationToken);

    Task<AdminUserDetail?> GetUserAsync(Guid userId, CancellationToken cancellationToken);

    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<PermissionDto>> GetPermissionsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminCategory>> GetCategoriesAsync(CancellationToken cancellationToken);

    Task<PagedResult<AdminProviderListItem>> GetProvidersAsync(AdminProviderFilter filter, ListQuery list, PageRequest page, CancellationToken cancellationToken);

    Task<AdminProviderAccount?> GetProviderAccountAsync(Guid providerId, CancellationToken cancellationToken);

    Task<PmVishwakarmaStatus> GetPmVishwakarmaAsync(Guid providerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminProviderApplication>> GetProviderApplicationsAsync(Guid providerId, CancellationToken cancellationToken);

    Task<JoiningFeeDto?> GetJoiningFeeAsync(Guid providerId, CancellationToken cancellationToken);

    Task<WelcomeKitDto?> GetWelcomeKitAsync(Guid providerId, CancellationToken cancellationToken);

    Task<IReadOnlyList<AdminEvidenceType>> GetEvidenceTypesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<CityProviderCount>> GetTopCitiesAsync(int count, CancellationToken cancellationToken);

    /// <summary>States and cities (not districts or localities), with operating status and provider counts.</summary>
    Task<IReadOnlyList<AdminRegion>> GetRegionsAsync(CancellationToken cancellationToken);

    /// <summary>The city's service scope and every active trade and service, or null when the id is not a city.</summary>
    Task<AdminRegionServices?> GetRegionServicesAsync(Guid cityId, CancellationToken cancellationToken);

    Task<PagedResult<AuditLogItem>> GetAuditLogAsync(string? entityType, ListQuery list, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Account type requests: waiting ones oldest first (default), or one status newest first.</summary>
    Task<PagedResult<AdminAccountTypeRequest>> GetAccountTypeRequestsAsync(string? status, ListQuery list, PageRequest page, CancellationToken cancellationToken);

    /// <summary>Visit charge requests: waiting ones oldest first (default), or one status newest first.</summary>
    Task<PagedResult<AdminVisitFeeRequest>> GetVisitFeeRequestsAsync(string? status, ListQuery list, PageRequest page, CancellationToken cancellationToken);
}

/// <summary>Changes made from the admin panel.</summary>
public interface IAdminWriteRepository
{
    Task<IReadOnlyList<string>> FindExistingRolesAsync(IReadOnlyCollection<string> roleCodes, CancellationToken cancellationToken);

    Task<IReadOnlyList<string>> FindExistingPermissionsAsync(IReadOnlyCollection<string> permissionCodes, CancellationToken cancellationToken);

    Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken);

    Task SetUserRolesAsync(Guid userId, IReadOnlyCollection<string> roleCodes, Guid grantedBy, CancellationToken cancellationToken);

    /// <summary>
    /// Whether an active Super Admin other than this user exists. Call inside a transaction: it also makes concurrent
    /// Super Admin removals wait for each other, so two of them cannot remove each other.
    /// </summary>
    Task<bool> LockOtherSuperAdminExistsAsync(Guid userId, CancellationToken cancellationToken);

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

    /// <summary>The trades and services listed for the city.</summary>
    Task<IReadOnlyList<Guid>> GetRegionCategoryIdsAsync(Guid cityId, CancellationToken cancellationToken);

    /// <summary>The active categories among the ids (a service counts only when its trade is active too).</summary>
    Task<IReadOnlyList<CategoryRef>> FindActiveCategoriesAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>Sets the city's service scope and replaces its listed categories.</summary>
    Task SetRegionServicesAsync(Guid cityId, string scope, IReadOnlyCollection<Guid> categoryIds, CancellationToken cancellationToken);

    /// <summary>The provider's status and user id, or null.</summary>
    Task<(string Status, Guid UserId)?> GetProviderStatusAsync(Guid providerId, CancellationToken cancellationToken);

    Task SuspendProviderAsync(Guid providerId, string reason, DateTimeOffset now, CancellationToken cancellationToken);

    Task ReactivateProviderAsync(Guid providerId, CancellationToken cancellationToken);

    Task UpsertJoiningFeeAsync(Guid providerId, JoiningFeeInput fee, Guid recordedBy, DateTimeOffset now, CancellationToken cancellationToken);

    Task DeleteJoiningFeeAsync(Guid providerId, CancellationToken cancellationToken);

    Task UpsertWelcomeKitAsync(Guid providerId, WelcomeKitInput kit, Guid updatedBy, DateTimeOffset now, CancellationToken cancellationToken);

    Task DeleteWelcomeKitAsync(Guid providerId, CancellationToken cancellationToken);

    Task<AdminEvidenceType?> GetEvidenceTypeAsync(Guid id, CancellationToken cancellationToken);

    Task<bool> EvidenceTypeCodeExistsAsync(string code, CancellationToken cancellationToken);

    Task CreateEvidenceTypeAsync(AdminEvidenceType type, CancellationToken cancellationToken);

    Task UpdateEvidenceTypeAsync(AdminEvidenceType type, CancellationToken cancellationToken);

    /// <summary>True when any of the professional's applications has a PM Vishwakarma certificate document.</summary>
    Task<bool> HasPmVishwakarmaCertificateAsync(Guid providerId, CancellationToken cancellationToken);

    /// <summary>Sets (adminId and now) or clears (null) the PM Vishwakarma confirmation.</summary>
    Task SetPmVishwakarmaAsync(Guid providerId, Guid? adminId, DateTimeOffset? verifiedAt, CancellationToken cancellationToken);

    /// <summary>The professional's account type, business name and team size band; null when not found.</summary>
    Task<(string AccountType, string? BusinessName, string? TeamSizeBand)?> GetAccountTypeAsync(Guid providerId, CancellationToken cancellationToken);

    /// <summary>
    /// Switches individual ⇄ business. A business gets its name, band and terms acceptance (now); an individual keeps
    /// its business name as a plain shop name, and its confirmed bookings lose their start codes.
    /// </summary>
    Task ChangeAccountTypeAsync(Guid providerId, string accountType, string? businessName, string? teamSizeBand, DateTimeOffset now,
        CancellationToken cancellationToken);

    /// <summary>The account type request locked for update; null when it does not exist.</summary>
    Task<AccountTypeRequestState?> LockAccountTypeRequestAsync(Guid requestId, CancellationToken cancellationToken);

    /// <summary>The professional's visit charge, whether a visit charge request is waiting and their user, locked; null when not found.</summary>
    Task<(long? VisitFeePaise, long? WaivedAbovePaise, bool RequestWaiting, Guid UserId)?> LockVisitFeeAsync(Guid providerId,
        CancellationToken cancellationToken);

    Task SetVisitFeeAsync(Guid providerId, long? visitFeePaise, long? waivedAbovePaise, CancellationToken cancellationToken);

    /// <summary>The visit charge request and the professional's current charge, locked for update; null when not found.</summary>
    Task<VisitFeeRequestState?> LockVisitFeeRequestAsync(Guid requestId, CancellationToken cancellationToken);

    /// <summary>Marks a pending visit charge request approved or rejected; approving also sets the professional's charge.</summary>
    Task DecideVisitFeeRequestAsync(VisitFeeRequestState request, bool approved, Guid adminId, string? reason, DateTimeOffset now,
        CancellationToken cancellationToken);

    /// <summary>Marks a pending request approved or rejected, with who decided and the reason.</summary>
    Task DecideAccountTypeRequestAsync(Guid requestId, bool approved, Guid adminId, string? reason, DateTimeOffset now,
        CancellationToken cancellationToken);
}
