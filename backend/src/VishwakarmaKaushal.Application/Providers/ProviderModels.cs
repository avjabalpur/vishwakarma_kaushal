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
    bool BusinessTermsAccepted = false);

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
    bool IsActive,
    long? VisitFeeWaivedAbovePaise = null);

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
    IReadOnlyList<BusinessFee>? BusinessFees = null);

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

public sealed record ServiceInput(
    Guid CategoryId, string? PricingType, long? PriceMinPaise, long? PriceMaxPaise, string? Unit, string? Notes,
    long? VisitFeeWaivedAbovePaise = null);

public sealed record CommunityInput(string? SubCommunity, string? SamajName, string? SamajCity, string? ReferenceName, string? ReferencePhone);

public sealed record StoredFile(Stream Content, string ContentType);

/// <summary>A provider's profile photo; Public when anyone may see it (approved provider), so it may be cached.</summary>
public sealed record ProfilePhotoFile(Stream Content, string ContentType, bool Public);
