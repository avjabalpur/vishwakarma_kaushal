using System.Text.RegularExpressions;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Application.Referrals;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Providers;
using VishwakarmaKaushal.Domain.Users;
using VishwakarmaKaushal.Domain.Verification;

namespace VishwakarmaKaushal.Application.Providers;

/// <summary>
/// Provider registration: start, profile, services, community details, documents, submit.
/// Everything is "me"-scoped: the provider is always looked up from the signed-in user, never from a client id.
/// </summary>
public sealed partial class ProviderOnboarding(
    IProviderRepository repository,
    IFileStorage files,
    IUserAccessCache accessCache,
    IAppSettings settings,
    ReferralLifecycle referrals,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    private const int MaxServices = 30;

    /// <summary>How far a GPS point may be from the chosen city's centre: the longest travel distance.</summary>
    private const double MaxCityDistanceKm = 100;

    public async Task<OnboardingState> GetStateAsync(CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        var evidenceTypes = await repository.GetEvidenceTypesAsync(ct).ConfigureAwait(false);
        var fees = new List<BusinessFee>();
        foreach (var band in TeamSizeBands.Ordered)
        {
            fees.Add(new BusinessFee(band, await settings.GetInt64Async(AppSettingKeys.BusinessFeePaise(band), ct).ConfigureAwait(false)));
        }

        var providerId = await repository.GetProviderIdAsync(userId, ct).ConfigureAwait(false);
        if (providerId is null)
        {
            return new OnboardingState(false, null, [], null, null, null, [], evidenceTypes, new OnboardingCompletion(false, false, false, false), fees);
        }

        var profile = await repository.GetProfileAsync(providerId.Value, ct).ConfigureAwait(false);
        var services = await repository.GetServicesAsync(providerId.Value, ct).ConfigureAwait(false);
        var application = await repository.GetOpenApplicationAsync(providerId.Value, ct).ConfigureAwait(false);
        var lastDecided = await repository.GetLastDecidedApplicationAsync(providerId.Value, ct).ConfigureAwait(false);
        var community = application is null ? null : await repository.GetCommunityAsync(application.Id, ct).ConfigureAwait(false);
        var documents = application is null ? [] : await repository.GetDocumentsAsync(application.Id, ct).ConfigureAwait(false);

        var completion = new OnboardingCompletion(
            Profile: profile is { Latitude: not null, Longitude: not null } && profile.DisplayName.Length >= 2,
            Services: services.Any(s => s.IsActive),
            Community: !string.IsNullOrWhiteSpace(community?.SubCommunity),
            Documents: evidenceTypes.Where(e => e.IsRequired).All(e => documents.Any(d => d.EvidenceTypeCode == e.Code)));

        var accountTypeRequest = await repository.GetLatestAccountTypeRequestAsync(providerId.Value, ct).ConfigureAwait(false);
        var visitFeeRequest = await repository.GetLatestVisitFeeRequestAsync(providerId.Value, ct).ConfigureAwait(false);
        return new OnboardingState(true, profile, services, application, lastDecided, community, documents, evidenceTypes, completion, fees,
            accountTypeRequest, visitFeeRequest, await GetJoiningFeeAsync(userId, providerId.Value, ct).ConfigureAwait(false));
    }

    private async Task<OwnJoiningFeeDto?> GetJoiningFeeAsync(Guid userId, Guid providerId, CancellationToken ct)
    {
        var amount = await settings.GetInt64Async(AppSettingKeys.ProviderJoiningFeeAmountPaise, ct).ConfigureAwait(false);
        if (amount <= 0 || !await settings.GetBooleanAsync(AppSettingKeys.ProviderJoiningFeeEnabled, ct).ConfigureAwait(false)) return null;

        var status = await repository.GetJoiningFeeStatusAsync(providerId, ct).ConfigureAwait(false)
            ?? (await referrals.WaivesJoiningFeeAsync(userId, ct).ConfigureAwait(false) ? "waived" : "pending");
        return new OwnJoiningFeeDto(amount, status,
            await settings.GetBooleanAsync(AppSettingKeys.ProviderJoiningFeeRequiredBeforeApproval, ct).ConfigureAwait(false),
            await settings.GetTextAsync(AppSettingKeys.CommissionPaymentInstructions, ct).ConfigureAwait(false));
    }

    /// <summary>Creates the provider profile and grants the provider role. The customer role stays.</summary>
    public async Task<Result> StartAsync(string? displayName, CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        var name = displayName?.Trim() ?? string.Empty;
        if (name.Length is < 2 or > 100)
        {
            return ProviderErrors.InvalidProfile;
        }

        if (await repository.GetProviderIdAsync(userId, ct).ConfigureAwait(false) is not null)
        {
            return ProviderErrors.AlreadyStarted;
        }

        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            if (await repository.CreateProviderAsync(userId, name, clock.UtcNow, ct).ConfigureAwait(false) is null) return ProviderErrors.AlreadyStarted;
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }

        await accessCache.InvalidateAsync(userId, ct).ConfigureAwait(false); // new provider permissions apply now
        return Result.Success();
    }

    /// <summary>After a rejection, opens a new draft application (the old one stays for the reviewers' history).</summary>
    public async Task<Result> ReapplyAsync(CancellationToken ct)
    {
        var providerId = await RequireProviderIdAsync(ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.LockAsync(providerId.Value, ct).ConfigureAwait(false);
        var profile = await repository.GetProfileAsync(providerId.Value, ct).ConfigureAwait(false);
        if (profile?.Status != "onboarding") return ProviderErrors.ReapplyNotNeeded;
        if (await repository.GetOpenApplicationAsync(providerId.Value, ct).ConfigureAwait(false) is not null) return Result.Success();

        await repository.CreateDraftApplicationAsync(providerId.Value, clock.UtcNow, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> UpdateProfileAsync(ProfileInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var providerId = await RequireProviderIdAsync(ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        var name = input.DisplayName?.Trim() ?? string.Empty;
        var languages = (input.Languages ?? []).Select(l => l?.Trim() ?? "").Distinct(StringComparer.Ordinal).ToArray();
        if (name.Length is < 2 or > 100
            || input.BusinessName?.Trim().Length > 120
            || input.Bio?.Trim().Length > 1000
            || input.ExperienceYears is < 0 or > 80
            || input.ServiceRadiusKm is null or < 1 or > 100
            || languages.Length > 10 || languages.Any(l => !Locale().IsMatch(l)))
        {
            return ProviderErrors.InvalidProfile;
        }

        if (input.BaseRegionId is not { } regionId)
        {
            return ProviderErrors.InvalidProfile;
        }

        // The city must be open to professionals (onboarding or live); a provider may keep the city they already have.
        var cityCenter = await repository.GetOfferedCityCenterAsync(regionId, providerId.Value, ct).ConfigureAwait(false);
        if (cityCenter is null)
        {
            return ProviderErrors.CityUnavailable;
        }

        // Location: the browser's GPS point when given (near the chosen city, or customers there would never find them),
        // otherwise the point already saved while the city stays the same, otherwise the chosen city's centre.
        var current = await repository.GetProfileAsync(providerId.Value, ct).ConfigureAwait(false);
        var point = cityCenter.Value;
        if (input.Latitude is { } lat && input.Longitude is { } lng && lat is >= 6 and <= 38 && lng is >= 68 and <= 98)
        {
            if (DistanceKm((lat, lng), cityCenter.Value) > MaxCityDistanceKm) return ProviderErrors.LocationTooFar;
            point = (lat, lng);
        }
        else if (current is { Latitude: { } savedLat, Longitude: { } savedLng } && current.BaseRegionId == regionId)
        {
            point = (savedLat, savedLng);
        }

        // Individual or business (docs/architecture/business-accounts.md). Left out: keep the current type. A business
        // needs its name, a team size band and, the first time, acceptance of responsibility for its workers. The type
        // can only change before approval.
        var accountType = input.AccountType ?? current?.AccountType ?? AccountTypes.Individual;
        if (!AccountTypes.All.Contains(accountType)) return ProviderErrors.InvalidProfile;
        if (current is not null && accountType != current.AccountType && current.Status != "onboarding") return ProviderErrors.AccountTypeLocked;

        var businessName = Clean(input.BusinessName);
        var isBusiness = accountType == AccountTypes.Business;
        if (isBusiness && (businessName is not { Length: >= 2 } || input.TeamSizeBand is null || !TeamSizeBands.All.Contains(input.TeamSizeBand)
            || !(input.AcceptBusinessTerms || current is { AccountType: AccountTypes.Business, BusinessTermsAccepted: true })))
        {
            return ProviderErrors.InvalidBusiness;
        }

        var clean = input with
        {
            DisplayName = name,
            BusinessName = businessName,
            Bio = Clean(input.Bio),
            Languages = languages,
            AccountType = accountType,
            TeamSizeBand = isBusiness ? input.TeamSizeBand : null,
        };
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.UpdateProfileAsync(providerId.Value, clean, point.Latitude, point.Longitude, clock.UtcNow, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// After approval, asks our team to switch individual ⇄ business (before approval the professional changes it in the
    /// profile). One request waits at a time; an admin approves (the switch applies) or rejects it with a reason.
    /// </summary>
    public async Task<Result> RequestAccountTypeAsync(AccountTypeRequestInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var providerId = await RequireProviderIdAsync(ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;
        var profile = await repository.GetProfileAsync(providerId.Value, ct).ConfigureAwait(false);
        if (profile is null) return ProviderErrors.NotStarted;
        if (profile.Status == "onboarding") return ProviderErrors.AccountTypeRequestNotNeeded;

        var name = Clean(input.BusinessName);
        var note = Clean(input.Note);
        var toBusiness = input.AccountType == AccountTypes.Business;
        if (input.AccountType is null || !AccountTypes.All.Contains(input.AccountType) || input.AccountType == profile.AccountType
            || note is { Length: > 500 }
            || (toBusiness && (name is not { Length: >= 2 and <= 120 } || input.TeamSizeBand is null
                || !TeamSizeBands.All.Contains(input.TeamSizeBand) || !input.AcceptBusinessTerms)))
        {
            return ProviderErrors.InvalidAccountTypeRequest;
        }

        var clean = input with { BusinessName = toBusiness ? name : null, TeamSizeBand = toBusiness ? input.TeamSizeBand : null, Note = note };
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.LockAsync(providerId.Value, ct).ConfigureAwait(false);
        if (await repository.GetLatestAccountTypeRequestAsync(providerId.Value, ct).ConfigureAwait(false) is { Status: "pending" })
        {
            return ProviderErrors.AccountTypeRequestPending;
        }

        await repository.CreateAccountTypeRequestAsync(providerId.Value, clean, clock.UtcNow, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Withdraws the request still waiting for our team.</summary>
    public async Task<Result> WithdrawAccountTypeRequestAsync(CancellationToken ct)
    {
        var providerId = await RequireProviderIdAsync(ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;
        return await repository.WithdrawAccountTypeRequestAsync(providerId.Value, ct).ConfigureAwait(false)
            ? Result.Success()
            : ProviderErrors.NoAccountTypeRequest;
    }

    /// <summary>
    /// Sets the visit charge for every booking (null: free visits) and the work amount above which it is not charged.
    /// Only before approval (the admin sees it in the application); afterwards a change is a request an admin approves
    /// (<see cref="RequestVisitFeeAsync"/>). Bookings copy both values when made, so a change never alters a booking.
    /// </summary>
    public async Task<Result> SetVisitFeeAsync(VisitFeeInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var providerId = await RequireProviderIdAsync(ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;
        var profile = await repository.GetProfileAsync(providerId.Value, ct).ConfigureAwait(false);
        if (profile is null) return ProviderErrors.NotStarted;
        if (profile.Status != "onboarding") return ProviderErrors.VisitFeeLocked;
        if (!VisitFee.IsValid(input.VisitFeePaise, input.WaivedAbovePaise)) return ProviderErrors.InvalidVisitFee;
        await repository.UpdateVisitFeeAsync(providerId.Value, input.VisitFeePaise, input.WaivedAbovePaise, ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// After approval, asks our team to change the visit charge, with the reason. One request waits at a time; an admin
    /// approves (the new charge applies to new bookings) or rejects it with a reason.
    /// </summary>
    public async Task<Result> RequestVisitFeeAsync(VisitFeeRequestInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var providerId = await RequireProviderIdAsync(ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;
        var profile = await repository.GetProfileAsync(providerId.Value, ct).ConfigureAwait(false);
        if (profile is null) return ProviderErrors.NotStarted;
        if (profile.Status == "onboarding") return ProviderErrors.VisitFeeRequestNotNeeded;

        var reason = Clean(input.Reason);
        if (!VisitFee.IsValid(input.VisitFeePaise, input.WaivedAbovePaise) || reason is not { Length: >= 5 and <= 500 }
            || (input.VisitFeePaise == profile.VisitFeePaise && input.WaivedAbovePaise == profile.VisitFeeWaivedAbovePaise))
        {
            return ProviderErrors.InvalidVisitFeeRequest;
        }

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.LockAsync(providerId.Value, ct).ConfigureAwait(false);
        if (await repository.GetLatestVisitFeeRequestAsync(providerId.Value, ct).ConfigureAwait(false) is { Status: "pending" })
        {
            return ProviderErrors.VisitFeeRequestPending;
        }

        await repository.CreateVisitFeeRequestAsync(providerId.Value, profile.VisitFeePaise, profile.VisitFeeWaivedAbovePaise,
            input with { Reason = reason }, clock.UtcNow, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Withdraws the visit charge request still waiting for our team.</summary>
    public async Task<Result> WithdrawVisitFeeRequestAsync(CancellationToken ct)
    {
        var providerId = await RequireProviderIdAsync(ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;
        return await repository.WithdrawVisitFeeRequestAsync(providerId.Value, ct).ConfigureAwait(false)
            ? Result.Success()
            : ProviderErrors.NoVisitFeeRequest;
    }

    public async Task<Result> SetServicesAsync(IReadOnlyList<ServiceInput>? services, CancellationToken ct)
    {
        var providerId = await RequireProviderIdAsync(ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        var list = services ?? [];
        if (list.Count is 0 or > MaxServices || list.Any(s => s is null) || list.Select(s => s.CategoryId).Distinct().Count() != list.Count)
        {
            return ProviderErrors.InvalidServices;
        }

        foreach (var s in list)
        {
            var pricing = PricingTypes.Validate(s.PricingType, s.PriceMinPaise, s.PriceMaxPaise, s.Unit);
            if (pricing.IsFailure) return pricing;
            if (s.Notes?.Length > 500 || s.Unit?.Length > 30) return ProviderErrors.InvalidPricing;
        }

        var valid = await repository.FindActiveServiceCategoriesAsync(list.Select(s => s.CategoryId).ToArray(), ct).ConfigureAwait(false);
        if (valid.Count != list.Count)
        {
            return ProviderErrors.InvalidServices;
        }

        var notOffered = await repository.FindServicesNotOfferedInCityAsync(providerId.Value, list.Select(s => s.CategoryId).ToArray(), ct)
            .ConfigureAwait(false);
        if (notOffered.Count > 0)
        {
            return ProviderErrors.ServiceUnavailableInCity;
        }

        var cleaned = list.Select(s => s with
        {
            PriceMinPaise = s.PricingType == PricingTypes.OnInspection ? null : s.PriceMinPaise,
            PriceMaxPaise = s.PricingType == PricingTypes.OnInspection ? null : s.PriceMaxPaise,
            Unit = Clean(s.Unit),
            Notes = Clean(s.Notes),
        }).ToList();

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.ReplaceServicesAsync(providerId.Value, cleaned, clock.UtcNow, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> SaveCommunityAsync(CommunityInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var editable = await RequireEditableApplicationAsync(ct).ConfigureAwait(false);
        if (editable.IsFailure) return editable.Error!;

        string? referencePhone = null;
        if (!string.IsNullOrWhiteSpace(input.ReferencePhone))
        {
            var parsed = PhoneNumber.Parse(input.ReferencePhone);
            if (parsed.IsFailure) return ProviderErrors.InvalidCommunity;
            referencePhone = parsed.Value.E164;
        }

        if (string.IsNullOrWhiteSpace(input.SubCommunity) || input.SubCommunity.Trim().Length > 80
            || input.SamajName?.Trim().Length > 120 || input.SamajCity?.Trim().Length > 80 || input.ReferenceName?.Trim().Length > 100)
        {
            return ProviderErrors.InvalidCommunity;
        }

        await repository.UpsertCommunityAsync(editable.Value, new CommunityInput(input.SubCommunity.Trim(), Clean(input.SamajName),
            Clean(input.SamajCity), Clean(input.ReferenceName), referencePhone), ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Stores one verification document. The file type is taken from its content (not its name). Uploading the same
    /// document type again replaces the previous file.
    /// </summary>
    /// <summary>
    /// Most uploads of one document type in an application. Every upload is kept, so this stops one person filling the
    /// storage.
    /// </summary>
    private const int MaxDocumentVersions = 10;

    public async Task<Result> UploadDocumentAsync(string? evidenceTypeCode, Stream? content, long length, bool consent, CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        if (!consent) return ProviderErrors.ConsentRequired;
        if (content is null || length is <= 0 or > FileRules.MaxDocumentBytes || string.IsNullOrWhiteSpace(evidenceTypeCode))
        {
            return ProviderErrors.InvalidDocument;
        }

        var editable = await RequireEditableApplicationAsync(ct).ConfigureAwait(false);
        if (editable.IsFailure) return editable.Error!;

        var evidenceType = await repository.GetEvidenceTypeAsync(evidenceTypeCode.Trim(), ct).ConfigureAwait(false);
        if (evidenceType is null) return ProviderErrors.InvalidDocument;

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct).ConfigureAwait(false);
        if (buffer.Length > FileRules.MaxDocumentBytes) return ProviderErrors.InvalidDocument;

        var contentType = FileRules.DetectContentType(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        if (contentType is null || !FileRules.DocumentTypes.Contains(contentType)) return ProviderErrors.InvalidDocument;

        buffer.Position = 0;
        var key = await files.SaveAsync(buffer, "documents", ct).ConfigureAwait(false);
        var added = false;
        try
        {
            await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
            added = await repository.AddDocumentAsync(userId, editable.Value, evidenceType.Value.Id, evidenceType.Value.Category,
                key, contentType, buffer.Length, MaxDocumentVersions, clock.UtcNow, ct).ConfigureAwait(false);
            if (added) await transaction.CommitAsync(ct).ConfigureAwait(false);
        }
        catch
        {
            await files.DeleteAsync(key, CancellationToken.None).ConfigureAwait(false); // don't leave an orphaned file
            throw;
        }

        if (added) return Result.Success();
        await files.DeleteAsync(key, CancellationToken.None).ConfigureAwait(false); // refused: never became a document
        return ProviderErrors.TooManyDocumentVersions;
    }

    /// <summary>Takes a document out of the application. The file stays on record (documents are never deleted).</summary>
    public async Task<Result> DeleteDocumentAsync(Guid documentId, CancellationToken ct)
    {
        var editable = await RequireEditableApplicationAsync(ct).ConfigureAwait(false);
        if (editable.IsFailure) return editable.Error!;

        return await repository.RemoveDocumentAsync(editable.Value, documentId, clock.UtcNow, ct).ConfigureAwait(false)
            ? Result.Success()
            : VerificationErrors.DocumentNotFound;
    }

    /// <summary>The provider's own uploaded document (for preview).</summary>
    public async Task<Result<StoredFile>> OpenOwnDocumentAsync(Guid documentId, CancellationToken ct)
    {
        var providerId = await RequireProviderIdAsync(ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        var file = await repository.GetOwnDocumentFileAsync(providerId.Value, documentId, ct).ConfigureAwait(false);
        if (file is null) return VerificationErrors.DocumentNotFound;

        var stream = await files.OpenReadAsync(file.Value.StorageKey, ct).ConfigureAwait(false);
        return stream is null ? VerificationErrors.DocumentNotFound : new StoredFile(stream, file.Value.ContentType);
    }

    public async Task<Result> SubmitAsync(CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        var providerId = await RequireProviderIdAsync(ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.LockAsync(providerId.Value, ct).ConfigureAwait(false);
        var state = await GetStateAsync(ct).ConfigureAwait(false);
        if (!state.Started || state.Application is null) return ProviderErrors.NotStarted;

        var allowed = ApplicationStatus.CanSubmit(state.Application.Status);
        if (allowed.IsFailure) return allowed;
        if (!state.Completion.IsComplete) return ProviderErrors.Incomplete;

        await repository.SetApplicationStatusAsync(state.Application.Id, state.Application.Status, ApplicationStatus.Submitted, userId, null,
            clock.UtcNow, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private async Task<Guid?> RequireProviderIdAsync(CancellationToken ct) =>
        await repository.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);

    /// <summary>The open application, if the provider may still change it.</summary>
    private async Task<Result<Guid>> RequireEditableApplicationAsync(CancellationToken ct)
    {
        var providerId = await RequireProviderIdAsync(ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        var application = await repository.GetOpenApplicationAsync(providerId.Value, ct).ConfigureAwait(false);
        if (application is null) return ProviderErrors.NotStarted;
        if (!ApplicationStatus.IsEditable(application.Status)) return VerificationErrors.NotEditable;
        return application.Id;
    }

    /// <summary>Straight-line distance between two points on the Earth.</summary>
    private static double DistanceKm((double Latitude, double Longitude) a, (double Latitude, double Longitude) b)
    {
        static double Rad(double degrees) => degrees * Math.PI / 180;
        var h = Math.Pow(Math.Sin(Rad(b.Latitude - a.Latitude) / 2), 2)
            + Math.Cos(Rad(a.Latitude)) * Math.Cos(Rad(b.Latitude)) * Math.Pow(Math.Sin(Rad(b.Longitude - a.Longitude) / 2), 2);
        return 2 * 6371 * Math.Asin(Math.Sqrt(h));
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    [GeneratedRegex("^[a-z]{2}(-[A-Z]{2})?$")]
    private static partial Regex Locale();
}
