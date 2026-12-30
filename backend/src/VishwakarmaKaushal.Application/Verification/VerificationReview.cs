using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Application.Settings;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Verification;

namespace VishwakarmaKaushal.Application.Verification;

public sealed record ApplicationQueueItem(
    Guid Id,
    Guid ProviderId,
    string DisplayName,
    string PhoneE164,
    string Status,
    DateTimeOffset? SubmittedAt,
    int DocumentCount,
    string? CityNameEn,
    string? CityNameHi);

public sealed record ApplicationEventDto(string? FromStatus, string ToStatus, string? ActorPhone, string? Note, DateTimeOffset CreatedAt);

/// <summary>A document the professional replaced or removed before the decision. The file is kept for reviewers.</summary>
public sealed record EarlierDocumentDto(Guid Id, string NameEn, string NameHi, DateTimeOffset UploadedAt, DateTimeOffset RemovedAt);

public sealed record ApplicationDetail(
    ApplicationDto Application,
    Guid ProviderUserId,
    string PhoneE164,
    ProviderProfileDto Profile,
    IReadOnlyList<ProviderServiceDto> Services,
    CommunityDetailsDto? Community,
    IReadOnlyList<DocumentDto> Documents,
    IReadOnlyList<EarlierDocumentDto> EarlierDocuments,
    IReadOnlyList<EvidenceTypeDto> EvidenceTypes,
    IReadOnlyList<ApplicationEventDto> Events);

public static class VerificationDecisions
{
    public const string Approve = "approve";
    public const string Reject = "reject";
    public const string RequestChanges = "request_changes";
}

public interface IVerificationReviewRepository
{
    Task<PagedResult<ApplicationQueueItem>> GetQueueAsync(string? status, ListQuery list, PageRequest page, CancellationToken ct);

    /// <summary>Application with provider id and user id, or null.</summary>
    Task<(ApplicationDto Application, Guid ProviderId, Guid UserId, string PhoneE164)?> GetApplicationAsync(Guid applicationId, CancellationToken ct);

    Task<IReadOnlyList<ApplicationEventDto>> GetEventsAsync(Guid applicationId, CancellationToken ct);

    /// <summary>Documents replaced or removed before the decision, newest first per type.</summary>
    Task<IReadOnlyList<EarlierDocumentDto>> GetEarlierDocumentsAsync(Guid applicationId, CancellationToken ct);

    Task ApproveProviderAsync(Guid providerId, DateTimeOffset now, CancellationToken ct);

    /// <summary>True when a joining fee is recorded for the provider (received or waived).</summary>
    Task<bool> HasJoiningFeeRecordAsync(Guid providerId, CancellationToken ct);

    Task<(string StorageKey, string ContentType, Guid ApplicationId)?> GetDocumentFileAsync(Guid documentId, CancellationToken ct);
}

/// <summary>
/// The admin side of provider verification: queue, details, decisions and document viewing.
/// Every decision and every document view is written to the audit log.
/// </summary>
public sealed class VerificationReview(
    IVerificationReviewRepository reviews,
    IProviderRepository providers,
    INotificationWriter notifications,
    IFileStorage files,
    IAppSettings settings,
    Referrals.ReferralLifecycle referrals,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    public Task<PagedResult<ApplicationQueueItem>> GetQueueAsync(string? status, ListQuery list, PageRequest page, CancellationToken ct) =>
        reviews.GetQueueAsync(string.IsNullOrWhiteSpace(status) ? null : status, list, page, ct);

    public async Task<Result<ApplicationDetail>> GetDetailAsync(Guid applicationId, CancellationToken ct)
    {
        var found = await reviews.GetApplicationAsync(applicationId, ct).ConfigureAwait(false);
        if (found is null) return VerificationErrors.ApplicationNotFound;

        var (application, providerId, userId, phone) = found.Value;
        var profile = await providers.GetProfileAsync(providerId, ct).ConfigureAwait(false);
        if (profile is null) return VerificationErrors.ApplicationNotFound;

        return new ApplicationDetail(
            application,
            userId,
            phone,
            profile,
            await providers.GetServicesAsync(providerId, ct).ConfigureAwait(false),
            await providers.GetCommunityAsync(applicationId, ct).ConfigureAwait(false),
            await providers.GetDocumentsAsync(applicationId, ct).ConfigureAwait(false),
            await reviews.GetEarlierDocumentsAsync(applicationId, ct).ConfigureAwait(false),
            await providers.GetEvidenceTypesAsync(ct).ConfigureAwait(false),
            await reviews.GetEventsAsync(applicationId, ct).ConfigureAwait(false));
    }

    /// <summary>Marks a submitted application as being reviewed (so other reviewers can see someone has it).</summary>
    public async Task<Result> StartReviewAsync(Guid applicationId, CancellationToken ct)
    {
        var found = await reviews.GetApplicationAsync(applicationId, ct).ConfigureAwait(false);
        if (found is null) return VerificationErrors.ApplicationNotFound;
        if (found.Value.Application.Status != ApplicationStatus.Submitted) return Result.Success();

        var actor = currentUser.RequireUserId();
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await providers.SetApplicationStatusAsync(applicationId, ApplicationStatus.Submitted, ApplicationStatus.UnderReview, actor, null,
            clock.UtcNow, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> DecideAsync(Guid applicationId, string? decision, string? reason, CancellationToken ct)
    {
        var found = await reviews.GetApplicationAsync(applicationId, ct).ConfigureAwait(false);
        if (found is null) return VerificationErrors.ApplicationNotFound;

        var (application, providerId, userId, _) = found.Value;
        var allowed = ApplicationStatus.CanDecide(application.Status);
        if (allowed.IsFailure) return allowed;

        var toStatus = decision switch
        {
            VerificationDecisions.Approve => ApplicationStatus.Approved,
            VerificationDecisions.Reject => ApplicationStatus.Rejected,
            VerificationDecisions.RequestChanges => ApplicationStatus.ChangesRequested,
            _ => null,
        };
        if (toStatus is null) return Error.Validation("verification.invalid_decision", "Choose approve, reject or request changes.");

        var note = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (toStatus != ApplicationStatus.Approved && (note is null || note.Length < 5)) return VerificationErrors.ReasonRequired;
        if (note?.Length > 1000) return VerificationErrors.ReasonRequired;

        if (toStatus == ApplicationStatus.Approved
            && await settings.GetBooleanAsync(AppSettingKeys.ProviderJoiningFeeEnabled, ct).ConfigureAwait(false)
            && await settings.GetBooleanAsync(AppSettingKeys.ProviderJoiningFeeRequiredBeforeApproval, ct).ConfigureAwait(false)
            && !await reviews.HasJoiningFeeRecordAsync(providerId, ct).ConfigureAwait(false)
            && !await referrals.WaivesJoiningFeeAsync(userId, ct).ConfigureAwait(false))
        {
            return VerificationErrors.JoiningFeeRequired;
        }

        var actor = currentUser.RequireUserId();
        var now = clock.UtcNow;
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await providers.SetApplicationStatusAsync(applicationId, application.Status, toStatus, actor, note, now, ct).ConfigureAwait(false);
        if (toStatus == ApplicationStatus.Approved)
        {
            await reviews.ApproveProviderAsync(providerId, now, ct).ConfigureAwait(false);
            await referrals.QualifyAsync(userId, Referrals.ReferralParties.Provider, actor, now, ct).ConfigureAwait(false);
        }

        await notifications.AddAsync(userId, $"verification.{toStatus}", new { applicationId, reason = note }, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(actor, "admin", $"verification.{decision}", "verification_application", applicationId,
            new { from = application.Status, to = toStatus, reason = note }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Streams a verification document to an authorized reviewer; the view itself is audited.</summary>
    public async Task<Result<StoredFile>> OpenDocumentAsync(Guid documentId, CancellationToken ct)
    {
        var file = await reviews.GetDocumentFileAsync(documentId, ct).ConfigureAwait(false);
        if (file is null) return VerificationErrors.DocumentNotFound;

        var stream = await files.OpenReadAsync(file.Value.StorageKey, ct).ConfigureAwait(false);
        if (stream is null) return VerificationErrors.DocumentNotFound;

        await audit.WriteAsync(new AuditEntry(currentUser.RequireUserId(), "admin", "verification.document_viewed", "verification_document",
            documentId, new { applicationId = file.Value.ApplicationId }), ct).ConfigureAwait(false);
        return new StoredFile(stream, file.Value.ContentType);
    }
}
