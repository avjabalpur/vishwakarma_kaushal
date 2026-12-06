namespace VishwakarmaKaushal.Application.Admin;

public sealed record AdminStats(
    long Users,
    long ApprovedProviders,
    long PendingApplications,
    long OpenRequests,
    long ActiveBookings,
    long OpenComplaints);

public sealed record AdminUserListItem(
    Guid Id,
    string Phone,
    string? DisplayName,
    string Status,
    IReadOnlyList<string> Roles,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastLoginAt);

public sealed record AdminUserDetail(
    Guid Id,
    string Phone,
    string? DisplayName,
    string PreferredLocale,
    string Status,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    bool HasProviderProfile,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastLoginAt);

public sealed record RoleDto(string Code, string Name, string? Description, bool IsSystem, IReadOnlyList<string> Permissions, long UserCount);

public sealed record PermissionDto(string Code, string Description);

public sealed record AdminCategory(
    Guid Id,
    Guid? ParentId,
    string Slug,
    string? Icon,
    int SortOrder,
    bool IsActive,
    string NameEn,
    string NameHi,
    bool HindiReviewed);

public sealed record AuditLogItem(
    Guid Id,
    DateTimeOffset OccurredAt,
    Guid? ActorUserId,
    string? ActorPhone,
    string ActorRole,
    string Action,
    string EntityType,
    Guid EntityId,
    string Changes);

/// <summary>
/// A state or city for the Locations page. Cities carry their operating status (hidden / onboarding / live),
/// service radius and how many professionals are based there (approved, and still registering or in review).
/// </summary>
public sealed record AdminRegion(
    Guid Id,
    Guid? ParentId,
    string Kind,
    string Slug,
    string NameEn,
    string NameHi,
    bool HindiReviewed,
    double? Latitude,
    double? Longitude,
    string OperatingStatus,
    int ServiceRadiusKm,
    long ApprovedProviders,
    long OtherProviders);
