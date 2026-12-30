using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Application.Providers;

/// <summary>Title: what was made. Place: town or area only. Year: when the work was done. CategoryId: the service (optional).</summary>
public sealed record PortfolioProjectInput(string? Title, Guid? CategoryId, string? Description, string? Place, int? Year);

public sealed record PortfolioPhoto(Guid FileId, string? Caption);

/// <summary>
/// One project. Status: published or hidden (by an admin, with HiddenReason). The service names are null when no
/// service was chosen.
/// </summary>
public sealed record PortfolioProject(
    Guid Id,
    string Title,
    Guid? CategoryId,
    string? CategoryNameEn,
    string? CategoryNameHi,
    string? Description,
    string? Place,
    int? Year,
    string Status,
    string? HiddenReason,
    DateTimeOffset CreatedAt,
    IReadOnlyList<PortfolioPhoto> Photos);

/// <summary>A service on a professional's public page, with its listed price; ProviderServiceId is what customers book.</summary>
public sealed record PublicProviderService(
    Guid ProviderServiceId,
    Guid CategoryId,
    string NameEn,
    string NameHi,
    string PricingType,
    long? PriceMinPaise,
    long? PriceMaxPaise,
    string? Unit);

/// <summary>
/// An approved professional's public page: who they are, their services and prices, and their published portfolio.
/// TakingBookings is false while they have paused new work. No phone number or address: those are shared only after a
/// booking is confirmed.
/// </summary>
public sealed record PublicProviderProfile(
    Guid Id,
    string DisplayName,
    string? BusinessName,
    Guid? PhotoId,
    string? Bio,
    int? ExperienceYears,
    IReadOnlyList<string> Languages,
    string? CityNameEn,
    string? CityNameHi,
    decimal RatingAvg,
    int RatingCount,
    int CompletedJobsCount,
    bool PmVishwakarma,
    bool TakingBookings,
    IReadOnlyList<PublicProviderService> Services,
    IReadOnlyList<PortfolioProject> Projects,
    string AccountType = "individual",
    string? TeamSizeBand = null,
    long? VisitFeePaise = null,
    long? VisitFeeWaivedAbovePaise = null);

/// <summary>A portfolio photo file to send back. Public: anyone may see it (cacheable).</summary>
public sealed record PortfolioPhotoFile(Stream Content, string ContentType, bool Public);

/// <summary>The fields checks need, read with a row lock.</summary>
public sealed record PortfolioProjectState(Guid Id, Guid ProviderId, Guid OwnerUserId, string Title, string Status, string? HiddenReason, int PhotoCount);

public static class PortfolioErrors
{
    public static readonly Error NotFound = Error.NotFound("portfolio.not_found", "Project not found.");

    public static readonly Error Invalid = Error.Validation(
        "portfolio.invalid",
        "Give the project a title (3 to 100 characters); keep the description under 1000 and the place under 80 characters; the year must be from 1950 to this year.");

    public static readonly Error UnknownService = Error.Validation("portfolio.unknown_service", "Choose one of the services in our list.");

    public static readonly Error TooManyProjects = Error.Validation("portfolio.too_many_projects", "You can show up to 20 projects. Delete one to add another.");

    public static readonly Error TooManyPhotos = Error.Validation("portfolio.too_many_photos", "A project can have up to 6 photos.");

    public static readonly Error InvalidPhoto = Error.Validation(
        "portfolio.invalid_photo", "Upload a JPG, PNG or WebP photo up to 5 MB; keep the caption under 200 characters.");

    public static readonly Error PhotoNotFound = Error.NotFound("portfolio.photo_not_found", "Photo not found.");

    public static readonly Error HideReasonRequired = Error.Validation(
        "portfolio.hide_reason_required", "Give the reason for hiding this project (up to 500 characters). The professional sees it.");

    public static readonly Error AlreadyHidden = Error.Conflict("portfolio.already_hidden", "This project is already hidden.");

    public static readonly Error NotHidden = Error.Conflict("portfolio.not_hidden", "This project is not hidden.");

    public static readonly Error ProviderNotFound = Error.NotFound("portfolio.provider_not_found", "This professional's page is not available.");
}

public interface IPortfolioRepository
{
    /// <summary>The professional's projects, newest first, with photos. Hidden ones only when asked.</summary>
    Task<IReadOnlyList<PortfolioProject>> ListAsync(Guid providerId, bool includeHidden, CancellationToken ct);

    Task<int> CountProjectsAsync(Guid providerId, CancellationToken ct);

    Task<bool> ServiceExistsAsync(Guid categoryId, CancellationToken ct);

    Task CreateAsync(Guid id, Guid providerId, PortfolioProjectInput input, DateTimeOffset now, CancellationToken ct);

    Task UpdateAsync(Guid projectId, PortfolioProjectInput input, CancellationToken ct);

    /// <summary>Deletes the project and its photos; returns the storage keys of the files to remove.</summary>
    Task<IReadOnlyList<string>> DeleteAsync(Guid projectId, DateTimeOffset now, CancellationToken ct);

    /// <summary>The project locked for update; null when it does not exist.</summary>
    Task<PortfolioProjectState?> LockAsync(Guid projectId, CancellationToken ct);

    Task AddPhotoAsync(Guid projectId, Guid providerId, Guid ownerUserId, string storageKey, string contentType, long sizeBytes, string? caption,
        DateTimeOffset now, CancellationToken ct);

    /// <summary>Removes one photo of the project; returns its storage key, or null when it is not in the project.</summary>
    Task<string?> RemovePhotoAsync(Guid projectId, Guid fileId, DateTimeOffset now, CancellationToken ct);

    Task HideAsync(Guid projectId, string reason, Guid adminId, DateTimeOffset now, CancellationToken ct);

    Task RestoreAsync(Guid projectId, CancellationToken ct);

    /// <summary>A portfolio photo with whether it may be shown to anyone (published project of an approved professional).</summary>
    Task<(string StorageKey, string ContentType, bool Public, Guid OwnerUserId)?> GetPhotoAsync(Guid providerId, Guid fileId, CancellationToken ct);

    /// <summary>An approved professional's public page without the projects; null when not approved or removed.</summary>
    Task<PublicProviderProfile?> GetPublicProfileAsync(Guid providerId, CancellationToken ct);
}

/// <summary>
/// The professional's portfolio: projects with up to 6 photos each, published at once on their public page. Admins
/// hide unsuitable projects (with a reason the professional sees) and restore them; both are audited. Photo metadata
/// (GPS location, camera details) is removed on upload.
/// </summary>
public sealed class ProviderPortfolio(
    IPortfolioRepository portfolio,
    IProviderRepository providers,
    IFileStorage files,
    INotificationWriter notifications,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    public async Task<Result<IReadOnlyList<PortfolioProject>>> ListOwnAsync(CancellationToken ct)
    {
        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;
        return (await portfolio.ListAsync(providerId.Value, true, ct).ConfigureAwait(false)).ToList();
    }

    public async Task<Result<Guid>> CreateAsync(PortfolioProjectInput input, CancellationToken ct)
    {
        var (clean, error) = await CleanAsync(input, ct).ConfigureAwait(false);
        if (error is not null) return error;

        var providerId = await providers.GetProviderIdAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        var now = clock.UtcNow;
        var id = Guid.CreateVersion7(now);
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        if (await portfolio.CountProjectsAsync(providerId.Value, ct).ConfigureAwait(false) >= PortfolioRules.MaxProjects)
        {
            return PortfolioErrors.TooManyProjects;
        }

        await portfolio.CreateAsync(id, providerId.Value, clean!, now, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return id;
    }

    /// <summary>Edits the project's details. A hidden project stays hidden.</summary>
    public async Task<Result> UpdateAsync(Guid projectId, PortfolioProjectInput input, CancellationToken ct)
    {
        var (clean, error) = await CleanAsync(input, ct).ConfigureAwait(false);
        if (error is not null) return error;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var project = await LockOwnAsync(projectId, ct).ConfigureAwait(false);
        if (project is null) return PortfolioErrors.NotFound;

        await portfolio.UpdateAsync(projectId, clean!, ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> DeleteAsync(Guid projectId, CancellationToken ct)
    {
        IReadOnlyList<string> keys;
        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            var project = await LockOwnAsync(projectId, ct).ConfigureAwait(false);
            if (project is null) return PortfolioErrors.NotFound;

            keys = await portfolio.DeleteAsync(projectId, clock.UtcNow, ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }

        foreach (var key in keys) await files.DeleteAsync(key, ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Adds a photo (JPG, PNG or WebP up to 5 MB) with an optional caption; its hidden metadata is removed first.</summary>
    public async Task<Result> AddPhotoAsync(Guid projectId, Stream? content, long length, string? caption, CancellationToken ct)
    {
        var cleanCaption = string.IsNullOrWhiteSpace(caption) ? null : caption.Trim();
        if (content is null || length is <= 0 or > FileRules.MaxPhotoBytes || cleanCaption is { Length: > PortfolioRules.MaxCaptionLength })
        {
            return PortfolioErrors.InvalidPhoto;
        }

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct).ConfigureAwait(false);
        if (buffer.Length is 0 or > FileRules.MaxPhotoBytes) return PortfolioErrors.InvalidPhoto;

        var raw = buffer.GetBuffer().AsSpan(0, (int)buffer.Length);
        var contentType = FileRules.DetectContentType(raw[..Math.Min(raw.Length, 16)]);
        if (contentType is null || !FileRules.PhotoTypes.Contains(contentType)) return PortfolioErrors.InvalidPhoto;

        var stripped = ImageMetadata.Strip(raw, contentType);
        if (stripped is null) return PortfolioErrors.InvalidPhoto;

        var userId = currentUser.RequireUserId();
        string? key = null;
        try
        {
            await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
            var project = await LockOwnAsync(projectId, ct).ConfigureAwait(false);
            if (project is null) return PortfolioErrors.NotFound;
            if (project.PhotoCount >= PortfolioRules.MaxPhotosPerProject) return PortfolioErrors.TooManyPhotos;

            using var cleanPhoto = new MemoryStream(stripped, writable: false);
            key = await files.SaveAsync(cleanPhoto, "portfolio", ct).ConfigureAwait(false);
            await portfolio.AddPhotoAsync(projectId, project.ProviderId, userId, key, contentType, stripped.Length, cleanCaption, clock.UtcNow, ct)
                .ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
            key = null;
            return Result.Success();
        }
        finally
        {
            // Not committed: don't leave an orphaned file.
            if (key is not null) await files.DeleteAsync(key, CancellationToken.None).ConfigureAwait(false);
        }
    }

    public async Task<Result> RemovePhotoAsync(Guid projectId, Guid fileId, CancellationToken ct)
    {
        string? key;
        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            var project = await LockOwnAsync(projectId, ct).ConfigureAwait(false);
            if (project is null) return PortfolioErrors.NotFound;

            key = await portfolio.RemovePhotoAsync(projectId, fileId, clock.UtcNow, ct).ConfigureAwait(false);
            if (key is null) return PortfolioErrors.PhotoNotFound;
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }

        await files.DeleteAsync(key, ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Admins: every project of a professional, hidden ones included.</summary>
    public async Task<IReadOnlyList<PortfolioProject>> ListForAdminAsync(Guid providerId, CancellationToken ct) =>
        await portfolio.ListAsync(providerId, true, ct).ConfigureAwait(false);

    /// <summary>An admin hides an unsuitable project; the professional is told why.</summary>
    public async Task<Result> HideAsync(Guid projectId, string? reason, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var clean = reason?.Trim();
        if (string.IsNullOrEmpty(clean) || clean.Length > PortfolioRules.MaxHiddenReasonLength) return PortfolioErrors.HideReasonRequired;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var project = await portfolio.LockAsync(projectId, ct).ConfigureAwait(false);
        if (project is null) return PortfolioErrors.NotFound;
        if (project.Status == PortfolioStatuses.Hidden) return PortfolioErrors.AlreadyHidden;

        await portfolio.HideAsync(projectId, clean, adminId, clock.UtcNow, ct).ConfigureAwait(false);
        await notifications.AddAsync(project.OwnerUserId, "provider.portfolio_hidden", new { projectId, title = project.Title, reason = clean }, ct)
            .ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "portfolio.hidden", "portfolio_project", projectId, new { Reason = clean }), ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> RestoreAsync(Guid projectId, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        var project = await portfolio.LockAsync(projectId, ct).ConfigureAwait(false);
        if (project is null) return PortfolioErrors.NotFound;
        if (project.Status != PortfolioStatuses.Hidden) return PortfolioErrors.NotHidden;

        await portfolio.RestoreAsync(projectId, ct).ConfigureAwait(false);
        await notifications.AddAsync(project.OwnerUserId, "provider.portfolio_restored", new { projectId, title = project.Title }, ct)
            .ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "portfolio.restored", "portfolio_project", projectId,
            new { OldReason = project.HiddenReason }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>An approved professional's public page with their published projects.</summary>
    public async Task<Result<PublicProviderProfile>> GetPublicProfileAsync(Guid providerId, CancellationToken ct)
    {
        var profile = await portfolio.GetPublicProfileAsync(providerId, ct).ConfigureAwait(false);
        if (profile is null) return PortfolioErrors.ProviderNotFound;
        var projects = await portfolio.ListAsync(providerId, false, ct).ConfigureAwait(false);
        return profile with { Projects = projects };
    }

    /// <summary>
    /// Opens a portfolio photo: anyone for a published project of an approved professional; otherwise only the
    /// professional and admins (<paramref name="canSeeAll"/>).
    /// </summary>
    public async Task<Result<PortfolioPhotoFile>> OpenPhotoAsync(Guid providerId, Guid fileId, bool canSeeAll, CancellationToken ct)
    {
        var photo = await portfolio.GetPhotoAsync(providerId, fileId, ct).ConfigureAwait(false);
        if (photo is not { } p) return PortfolioErrors.PhotoNotFound;
        if (!p.Public && !canSeeAll && p.OwnerUserId != currentUser.UserId) return PortfolioErrors.PhotoNotFound;

        var stream = await files.OpenReadAsync(p.StorageKey, ct).ConfigureAwait(false);
        return stream is null ? PortfolioErrors.PhotoNotFound : new PortfolioPhotoFile(stream, p.ContentType, p.Public);
    }

    private async Task<PortfolioProjectState?> LockOwnAsync(Guid projectId, CancellationToken ct)
    {
        var project = await portfolio.LockAsync(projectId, ct).ConfigureAwait(false);
        return project is not null && project.OwnerUserId == currentUser.RequireUserId() ? project : null;
    }

    private async Task<(PortfolioProjectInput? Clean, Error? Error)> CleanAsync(PortfolioProjectInput input, CancellationToken ct)
    {
        static string? Trim(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        var title = Trim(input.Title);
        var description = Trim(input.Description);
        var place = Trim(input.Place);
        var thisYear = clock.UtcNow.Year;
        if (title is null || title.Length is < PortfolioRules.MinTitleLength or > PortfolioRules.MaxTitleLength
            || description is { Length: > PortfolioRules.MaxDescriptionLength } || place is { Length: > PortfolioRules.MaxPlaceLength }
            || input.Year is { } year && (year < PortfolioRules.MinYear || year > thisYear))
        {
            return (null, PortfolioErrors.Invalid);
        }

        if (input.CategoryId is { } categoryId && !await portfolio.ServiceExistsAsync(categoryId, ct).ConfigureAwait(false))
        {
            return (null, PortfolioErrors.UnknownService);
        }

        return (new PortfolioProjectInput(title, input.CategoryId, description, place, input.Year), null);
    }
}
