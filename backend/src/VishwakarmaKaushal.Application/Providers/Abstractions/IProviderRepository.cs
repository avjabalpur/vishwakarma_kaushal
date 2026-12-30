namespace VishwakarmaKaushal.Application.Providers.Abstractions;

/// <summary>Provider profile, services and verification application data (Dapper in Infrastructure).</summary>
public interface IProviderRepository
{
    Task<Guid?> GetProviderIdAsync(Guid userId, CancellationToken ct);

    /// <summary>Locks the professional's row until the transaction ends, so the same action sent twice runs one after the other.</summary>
    Task LockAsync(Guid providerId, CancellationToken ct);

    Task<ProviderProfileDto?> GetProfileAsync(Guid providerId, CancellationToken ct);

    Task<IReadOnlyList<ProviderServiceDto>> GetServicesAsync(Guid providerId, CancellationToken ct);

    /// <summary>The open application (draft, submitted, under review or changes requested), if any.</summary>
    Task<ApplicationDto?> GetOpenApplicationAsync(Guid providerId, CancellationToken ct);

    Task<ApplicationDto?> GetLastDecidedApplicationAsync(Guid providerId, CancellationToken ct);

    Task<CommunityDetailsDto?> GetCommunityAsync(Guid applicationId, CancellationToken ct);

    /// <summary>The application's current documents (not the replaced or removed ones).</summary>
    Task<IReadOnlyList<DocumentDto>> GetDocumentsAsync(Guid applicationId, CancellationToken ct);

    Task<IReadOnlyList<EvidenceTypeDto>> GetEvidenceTypesAsync(CancellationToken ct);

    /// <summary>Creates the provider profile, grants the provider role, and opens a draft application. Null when one exists already.</summary>
    Task<Guid?> CreateProviderAsync(Guid userId, string displayName, DateTimeOffset now, CancellationToken ct);

    Task<Guid> CreateDraftApplicationAsync(Guid providerId, DateTimeOffset now, CancellationToken ct);

    /// <summary>Centre point of an active city region, or null.</summary>
    /// <summary>The city's centre when it is open to professionals (onboarding or live) or is already this provider's city.</summary>
    Task<(double Latitude, double Longitude)?> GetOfferedCityCenterAsync(Guid regionId, Guid providerId, CancellationToken ct);

    /// <summary>Saves the profile; the business terms keep their first acceptance time and are cleared for an individual.</summary>
    Task UpdateProfileAsync(Guid providerId, ProfileInput input, double latitude, double longitude, DateTimeOffset now, CancellationToken ct);

    /// <summary>Ids of active services (leaf categories under an active trade) among the given ids.</summary>
    Task<IReadOnlyList<Guid>> FindActiveServiceCategoriesAsync(IReadOnlyCollection<Guid> categoryIds, CancellationToken ct);

    /// <summary>
    /// Ids among the given ones that the provider's base city does not offer and that the provider does not already offer
    /// (services they have keep working when a city is narrowed). Empty when the provider has no city yet.
    /// </summary>
    Task<IReadOnlyList<Guid>> FindServicesNotOfferedInCityAsync(Guid providerId, IReadOnlyCollection<Guid> categoryIds, CancellationToken ct);

    Task ReplaceServicesAsync(Guid providerId, IReadOnlyList<ServiceInput> services, DateTimeOffset now, CancellationToken ct);

    Task UpsertCommunityAsync(Guid applicationId, CommunityInput input, CancellationToken ct);

    Task<(Guid Id, string Category)?> GetEvidenceTypeAsync(string code, CancellationToken ct);

    /// <summary>
    /// Stores the document rows (file, consent, document). The previous document of this type is marked removed and kept:
    /// verification documents are never deleted. False when the type already has <paramref name="maxVersions"/> uploads.
    /// </summary>
    Task<bool> AddDocumentAsync(Guid userId, Guid applicationId, Guid evidenceTypeId, string evidenceCategory,
        string storageKey, string contentType, long sizeBytes, int maxVersions, DateTimeOffset now, CancellationToken ct);

    /// <summary>Takes the document out of the application; the file is kept. False when it is not a current document of it.</summary>
    Task<bool> RemoveDocumentAsync(Guid applicationId, Guid documentId, DateTimeOffset now, CancellationToken ct);

    /// <summary>
    /// Sets the profile photo (or removes it, when storageKey is null). The old file row is marked deleted; returns the
    /// old storage key so the caller can delete the stored file.
    /// </summary>
    Task<string?> SetProfilePhotoAsync(Guid providerId, Guid userId, string? storageKey, string? contentType, long sizeBytes,
        DateTimeOffset now, CancellationToken ct);

    Task<(string StorageKey, string ContentType, string ProviderStatus, Guid OwnerUserId)?> GetProfilePhotoAsync(Guid providerId, CancellationToken ct);

    Task SetApplicationStatusAsync(Guid applicationId, string fromStatus, string toStatus, Guid actorUserId, string? note,
        DateTimeOffset now, CancellationToken ct);

    /// <summary>Storage key and content type of a document owned by this provider's applications.</summary>
    Task<(string StorageKey, string ContentType)?> GetOwnDocumentFileAsync(Guid providerId, Guid documentId, CancellationToken ct);

    Task UpdateVisitFeeAsync(Guid providerId, long? visitFeePaise, long? waivedAbovePaise, CancellationToken ct);

    /// <summary>The professional's most recent visit charge request; null when there is none.</summary>
    Task<VisitFeeRequestDto?> GetLatestVisitFeeRequestAsync(Guid providerId, CancellationToken ct);

    /// <summary>Adds a pending request, keeping the current charge it replaces (the input is already checked).</summary>
    Task CreateVisitFeeRequestAsync(Guid providerId, long? fromVisitFeePaise, long? fromWaivedAbovePaise, VisitFeeRequestInput input,
        DateTimeOffset now, CancellationToken ct);

    /// <summary>Withdraws the pending visit charge request; false when there is none.</summary>
    Task<bool> WithdrawVisitFeeRequestAsync(Guid providerId, CancellationToken ct);

    /// <summary>The professional's most recent account type request; null when there is none.</summary>
    Task<AccountTypeRequestDto?> GetLatestAccountTypeRequestAsync(Guid providerId, CancellationToken ct);

    /// <summary>Adds a pending request (the input is already checked and cleaned).</summary>
    Task CreateAccountTypeRequestAsync(Guid providerId, AccountTypeRequestInput input, DateTimeOffset now, CancellationToken ct);

    /// <summary>"received" or "waived" as recorded by an admin; null while nothing is recorded.</summary>
    Task<string?> GetJoiningFeeStatusAsync(Guid providerId, CancellationToken ct);

    /// <summary>Withdraws the pending request; false when there is none.</summary>
    Task<bool> WithdrawAccountTypeRequestAsync(Guid providerId, CancellationToken ct);
}

/// <summary>In-app notifications. Text is rendered by the apps from Type + Data, in the user's language.</summary>
public interface INotificationWriter
{
    Task AddAsync(Guid userId, string type, object data, CancellationToken ct);
}
