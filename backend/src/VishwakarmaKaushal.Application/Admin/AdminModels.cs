namespace VishwakarmaKaushal.Application.Admin;

public sealed record AdminStats(
    long Users,
    long ApprovedProviders,
    long PendingApplications,
    long OpenRequests,
    long ActiveBookings,
    long OpenComplaints,
    long ApplicationsWaitingOverTwoDays = 0,
    long ApprovedThisWeek = 0,
    long RegisteringProviders = 0,
    long SuspendedProviders = 0,
    long FeesPending = 0,
    long KitsToSend = 0,
    bool JoiningFeeEnabled = false,
    bool WelcomeKitEnabled = false,
    IReadOnlyList<CityProviderCount>? TopCities = null);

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

/// <summary>Reserved: only the Super Admin role holds it; it cannot be added to another role.</summary>
public sealed record PermissionDto(string Code, string Description, bool Reserved);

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

/// <summary>EntityName: whom or what the action affected, in words (a user's name or phone, a booking code…); null when unknown.</summary>
public sealed record AuditLogItem(
    Guid Id,
    DateTimeOffset OccurredAt,
    Guid? ActorUserId,
    string? ActorPhone,
    string ActorRole,
    string Action,
    string EntityType,
    Guid EntityId,
    string? EntityName,
    string Changes);

/// <summary>
/// A state or city for the Locations page. Cities carry their operating status (hidden / onboarding / live),
/// service radius and how many professionals are based there (approved, and still registering or in review).
/// ServiceScope: "all" services, or "selected" ones; SelectedTrades counts the trades with at least one selected service.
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
    long OtherProviders,
    string ServiceScope = "all",
    long SelectedTrades = 0);

/// <summary>Which services a city offers: all, or the selected trades and services.</summary>
public sealed record AdminRegionServices(Guid RegionId, string ServiceScope, IReadOnlyList<AdminRegionService> Items);

/// <summary>
/// An active trade (ParentId null) or service for a city's service picker. Selected: listed for the city (a selected
/// trade covers all its services). Providers: professionals based in the city (approved or registering) who offer it.
/// </summary>
public sealed record AdminRegionService(Guid Id, Guid? ParentId, string NameEn, string NameHi, bool Selected, long Providers);

/// <summary>A category id with its trade (null for a trade itself).</summary>
public sealed record CategoryRef(Guid Id, Guid? ParentId);

/// <summary>One professional in the admin list. Fee/kit status are null when nothing is recorded yet.</summary>
public sealed record AdminProviderListItem(
    Guid Id,
    Guid UserId,
    string DisplayName,
    string Phone,
    string Status,
    bool IsAvailable,
    string? CityNameEn,
    string? CityNameHi,
    int ServiceCount,
    string? ApplicationStatus,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ApprovedAt,
    string? JoiningFeeStatus,
    string? WelcomeKitStatus,
    string AccountType = "individual",
    string? TeamSizeBand = null,
    string? BusinessName = null);

/// <summary>Filters for the professionals list. FollowUp: "fee_pending" or "kit_pending" (approved, nothing recorded).</summary>
public sealed record AdminProviderFilter(string? Status, Guid? RegionId, Guid? CategoryId, string? FollowUp);

public sealed record AdminProviderApplication(Guid Id, string Status, DateTimeOffset? SubmittedAt, DateTimeOffset? DecidedAt, string? DecisionReason);

public sealed record JoiningFeeDto(
    string Status,
    long? AmountPaise,
    string? Method,
    string? Reference,
    DateOnly? ReceivedOn,
    string? Note,
    string? RecordedByName,
    DateTimeOffset RecordedAt);

public sealed record WelcomeKitDto(string Status, DateOnly SentOn, DateOnly? DeliveredOn, string? Note, string? UpdatedByName, DateTimeOffset UpdatedAt);

/// <summary>Account facts about a professional that the provider profile does not carry.</summary>
public sealed record AdminProviderAccount(
    Guid ProviderId,
    Guid UserId,
    string Phone,
    string UserStatus,
    string? CityNameEn,
    string? CityNameHi,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ApprovedAt,
    DateTimeOffset? SuspendedAt);

public sealed record AdminProviderDetail(
    AdminProviderAccount Account,
    Providers.ProviderProfileDto Profile,
    IReadOnlyList<Providers.ProviderServiceDto> Services,
    IReadOnlyList<AdminProviderApplication> Applications,
    JoiningFeeDto? JoiningFee,
    WelcomeKitDto? WelcomeKit,
    bool JoiningFeeEnabled,
    bool WelcomeKitEnabled,
    PmVishwakarmaStatus? PmVishwakarma = null);

/// <summary>
/// Whether the professional uploaded a PM Vishwakarma certificate or ID card, and when an admin confirmed it. Confirmed
/// professionals are shown first in search with a badge.
/// </summary>
public sealed record PmVishwakarmaStatus(bool HasCertificate, DateTimeOffset? VerifiedAt, string? VerifiedByName);

/// <summary>A verification document type with both languages, for the admin screen. Locked types cannot be made optional or turned off.</summary>
public sealed record AdminEvidenceType(
    Guid Id,
    string Code,
    string Category,
    bool IsRequired,
    bool IsActive,
    bool IsLocked,
    int SortOrder,
    string NameEn,
    string NameHi,
    string? HelpEn,
    string? HelpHi,
    bool HindiReviewed,
    long DocumentCount);

/// <summary>A city with how many approved professionals are based there (dashboard).</summary>
public sealed record CityProviderCount(Guid RegionId, string NameEn, string NameHi, long ApprovedProviders);

/// <summary>
/// A professional's request to switch individual ⇄ business, with their current type for comparison. Status: pending,
/// approved, rejected or withdrawn.
/// </summary>
public sealed record AdminAccountTypeRequest(
    Guid Id,
    Guid ProviderId,
    string ProviderName,
    string Phone,
    string CurrentType,
    string? CurrentBusinessName,
    string? CurrentTeamSizeBand,
    string RequestedType,
    string? BusinessName,
    string? TeamSizeBand,
    string? Note,
    string Status,
    string? DecisionReason,
    string? DecidedByName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt);

/// <summary>The fields a decision needs, read with a row lock.</summary>
public sealed record AccountTypeRequestState(
    Guid Id, Guid ProviderId, Guid ProviderUserId, string RequestedType, string? BusinessName, string? TeamSizeBand, string Status);

/// <summary>
/// A professional's request to change the visit charge: the charge now (Current*), the one it replaced when sent (From*),
/// the one wanted (VisitFeePaise null: free visits) and their reason. Status: pending, approved, rejected or withdrawn.
/// </summary>
public sealed record AdminVisitFeeRequest(
    Guid Id,
    Guid ProviderId,
    string ProviderName,
    string? BusinessName,
    string Phone,
    long? CurrentVisitFeePaise,
    long? CurrentWaivedAbovePaise,
    long? FromVisitFeePaise,
    long? FromWaivedAbovePaise,
    long? VisitFeePaise,
    long? WaivedAbovePaise,
    string Reason,
    string Status,
    string? DecisionReason,
    string? DecidedByName,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt);

/// <summary>The fields a visit charge decision needs, read with a row lock.</summary>
public sealed record VisitFeeRequestState(
    Guid Id, Guid ProviderId, Guid ProviderUserId, long? VisitFeePaise, long? WaivedAbovePaise, string Status, long? CurrentVisitFeePaise,
    long? CurrentWaivedAbovePaise);
