namespace VishwakarmaKaushal.Application.Providers;

public sealed record ProviderProfileDto(
    Guid Id,
    string DisplayName,
    string? BusinessName,
    string? Bio,
    int? ExperienceYears,
    Guid? BaseRegionId,
    double? Latitude,
    double? Longitude,
    int ServiceRadiusKm,
    string Status,
    bool IsAvailable,
    IReadOnlyList<string> Languages,
    decimal RatingAvg,
    int RatingCount,
    int CompletedJobsCount,
    string? SuspensionReason = null,
    Guid? PhotoId = null,
    string AccountType = "individual",
    string? TeamSizeBand = null,
    bool BusinessTermsAccepted = false,
    long? VisitFeePaise = null,
    long? VisitFeeWaivedAbovePaise = null);

public sealed record ProviderServiceDto(
    Guid Id,
    Guid CategoryId,
    string CategoryNameEn,
    string CategoryNameHi,
    string PricingType,
    long? PriceMinPaise,
    long? PriceMaxPaise,
    string? Unit,
    string? Notes,
    bool IsActive);

public sealed record ApplicationDto(Guid Id, string Status, DateTimeOffset? SubmittedAt, DateTimeOffset? DecidedAt, string? DecisionReason);

public sealed record CommunityDetailsDto(
    string? SubCommunity,
    string? SamajName,
    string? SamajCity,
    string? ReferenceName,
    string? ReferencePhone);

public sealed record DocumentDto(Guid Id, string EvidenceTypeCode, string ContentType, long SizeBytes, string ReviewStatus, string? ReviewNote, DateTimeOffset UploadedAt);

/// <summary>A document type a professional can upload. Help texts are written by admins (optional).</summary>
public sealed record EvidenceTypeDto(string Code, string Category, bool IsRequired, string NameEn, string NameHi, string? HelpEn, string? HelpHi);

public sealed record OnboardingCompletion(bool Profile, bool Services, bool Community, bool Documents)
{
    public bool IsComplete => Profile && Services && Community && Documents;
}

/// <summary>
/// The joining fee as the professional sees it, while it is switched on. Status: pending, received or waived.
/// PaymentInstructions: how to pay the platform, as written by admins; empty when not set.
/// </summary>
public sealed record OwnJoiningFeeDto(long AmountPaise, string Status, bool RequiredBeforeApproval, string PaymentInstructions);

/// <summary>Everything the onboarding screens need in one call.</summary>
public sealed record OnboardingState(
    bool Started,
    ProviderProfileDto? Profile,
    IReadOnlyList<ProviderServiceDto> Services,
    ApplicationDto? Application,
    ApplicationDto? LastDecidedApplication,
    CommunityDetailsDto? Community,
    IReadOnlyList<DocumentDto> Documents,
    IReadOnlyList<EvidenceTypeDto> EvidenceTypes,
    OnboardingCompletion Completion,
    IReadOnlyList<BusinessFee>? BusinessFees = null,
    AccountTypeRequestDto? AccountTypeRequest = null,
    VisitFeeRequestDto? VisitFeeRequest = null,
    OwnJoiningFeeDto? JoiningFee = null);

/// <summary>
/// The professional's latest request to change the visit charge after approval: the charge it replaces (From*), the new
/// one (VisitFeePaise null: free visits) and their reason. Status: pending, approved, rejected (DecisionReason) or withdrawn.
/// </summary>
public sealed record VisitFeeRequestDto(
    Guid Id,
    long? FromVisitFeePaise,
    long? FromWaivedAbovePaise,
    long? VisitFeePaise,
    long? WaivedAbovePaise,
    string Reason,
    string Status,
    string? DecisionReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt);

/// <summary>The visit charge wanted (null: free visits), the waiver amount and why (5-500 characters).</summary>
public sealed record VisitFeeRequestInput(long? VisitFeePaise, long? WaivedAbovePaise, string? Reason);

/// <summary>
/// The professional's latest request to switch individual ⇄ business. Status: pending (waiting for an admin), approved,
/// rejected (DecisionReason says why) or withdrawn.
/// </summary>
public sealed record AccountTypeRequestDto(
    Guid Id,
    string RequestedType,
    string? BusinessName,
    string? TeamSizeBand,
    string? Note,
    string Status,
    string? DecisionReason,
    DateTimeOffset CreatedAt,
    DateTimeOffset? DecidedAt);

/// <summary>
/// AccountType: the type wanted. For business: BusinessName, TeamSizeBand and AcceptBusinessTerms. Note: optional, for
/// the admin (up to 500 characters).
/// </summary>
public sealed record AccountTypeRequestInput(string? AccountType, string? BusinessName, string? TeamSizeBand, bool AcceptBusinessTerms,
    string? Note);

/// <summary>The business fee admins set for a team size band (paise; 0 when not set). Shown only; not collected.</summary>
public sealed record BusinessFee(string TeamSizeBand, long AmountPaise);

public sealed record ProfileInput(
    string? DisplayName,
    string? BusinessName,
    string? Bio,
    int? ExperienceYears,
    Guid? BaseRegionId,
    double? Latitude,
    double? Longitude,
    int? ServiceRadiusKm,
    IReadOnlyList<string>? Languages,
    string? AccountType = null,
    string? TeamSizeBand = null,
    bool AcceptBusinessTerms = false);

public sealed record ServiceInput(Guid CategoryId, string? PricingType, long? PriceMinPaise, long? PriceMaxPaise, string? Unit, string? Notes);

/// <summary>The professional's visit charge (null: free visits) and the work amount above which it is not charged.</summary>
public sealed record VisitFeeInput(long? VisitFeePaise, long? WaivedAbovePaise);

public sealed record CommunityInput(string? SubCommunity, string? SamajName, string? SamajCity, string? ReferenceName, string? ReferencePhone);

public sealed record StoredFile(Stream Content, string ContentType);

/// <summary>A provider's profile photo; Public when anyone may see it (approved provider), so it may be cached.</summary>
public sealed record ProfilePhotoFile(Stream Content, string ContentType, bool Public);
