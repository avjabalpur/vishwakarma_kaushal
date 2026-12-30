using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Providers.Abstractions;
using VishwakarmaKaushal.Domain.Common;
using VishwakarmaKaushal.Domain.Providers;

namespace VishwakarmaKaushal.Application.Providers;

/// <summary>
/// A provider's profile photo. Customers see it once the provider is approved; before that only the provider and the
/// review team can open it. The file type is taken from its content, never its name.
/// </summary>
public sealed class ProviderPhoto(
    IProviderRepository providers,
    IFileStorage files,
    INotificationWriter notifications,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    public static readonly Error InvalidPhoto =
        Error.Validation("provider.invalid_photo", "Upload a JPG, PNG or WebP photo up to 5 MB.");

    public static readonly Error PhotoNotFound = Error.NotFound("provider.photo_not_found", "There is no photo.");

    /// <summary>Stores a new photo for the signed-in provider, replacing the old one.</summary>
    public async Task<Result> UploadAsync(Stream? content, long length, CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        if (content is null || length is <= 0 or > FileRules.MaxPhotoBytes) return InvalidPhoto;

        var providerId = await providers.GetProviderIdAsync(userId, ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct).ConfigureAwait(false);
        if (buffer.Length is 0 or > FileRules.MaxPhotoBytes) return InvalidPhoto;

        var contentType = FileRules.DetectContentType(buffer.GetBuffer().AsSpan(0, (int)Math.Min(buffer.Length, 16)));
        if (contentType is null || !FileRules.PhotoTypes.Contains(contentType)) return InvalidPhoto;

        // Anyone can see this photo, so its hidden metadata (GPS location, camera) is removed first.
        var stripped = ImageMetadata.Strip(buffer.GetBuffer().AsSpan(0, (int)buffer.Length), contentType);
        if (stripped is null) return InvalidPhoto;

        using var cleanPhoto = new MemoryStream(stripped, writable: false);
        var key = await files.SaveAsync(cleanPhoto, "photos", ct).ConfigureAwait(false);
        string? oldKey;
        try
        {
            await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
            oldKey = await providers.SetProfilePhotoAsync(providerId.Value, userId, key, contentType, stripped.Length, clock.UtcNow, ct)
                .ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }
        catch
        {
            await files.DeleteAsync(key, CancellationToken.None).ConfigureAwait(false); // don't leave an orphaned file
            throw;
        }

        if (oldKey is not null) await files.DeleteAsync(oldKey, ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>The signed-in provider removes their own photo.</summary>
    public async Task<Result> RemoveOwnAsync(CancellationToken ct)
    {
        var userId = currentUser.RequireUserId();
        var providerId = await providers.GetProviderIdAsync(userId, ct).ConfigureAwait(false);
        if (providerId is null) return ProviderErrors.NotStarted;
        return await RemoveAsync(providerId.Value, userId, ct).ConfigureAwait(false);
    }

    /// <summary>An admin removes an unsuitable photo; the provider is told and the action is audited.</summary>
    public async Task<Result> RemoveByAdminAsync(Guid providerId, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var photo = await providers.GetProfilePhotoAsync(providerId, ct).ConfigureAwait(false);
        if (photo is null) return PhotoNotFound;

        string? oldKey;
        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            oldKey = await providers.SetProfilePhotoAsync(providerId, adminId, null, null, 0, clock.UtcNow, ct).ConfigureAwait(false);
            await notifications.AddAsync(photo.Value.OwnerUserId, "provider.photo_removed", new { }, ct).ConfigureAwait(false);
            await audit.WriteAsync(new AuditEntry(adminId, "admin", "provider.photo_removed", "provider", providerId), ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }

        if (oldKey is not null) await files.DeleteAsync(oldKey, ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>
    /// Opens a provider's photo. Anyone may see an approved provider's photo; otherwise only the provider and people
    /// who review providers (<paramref name="canSeeAll"/>).
    /// </summary>
    public async Task<Result<ProfilePhotoFile>> OpenAsync(Guid providerId, bool canSeeAll, CancellationToken ct)
    {
        var photo = await providers.GetProfilePhotoAsync(providerId, ct).ConfigureAwait(false);
        if (photo is null) return PhotoNotFound;

        var isPublic = photo.Value.ProviderStatus == "approved";
        if (!isPublic && !canSeeAll && photo.Value.OwnerUserId != currentUser.UserId) return PhotoNotFound;

        var stream = await files.OpenReadAsync(photo.Value.StorageKey, ct).ConfigureAwait(false);
        return stream is null ? PhotoNotFound : new ProfilePhotoFile(stream, photo.Value.ContentType, isPublic);
    }

    private async Task<Result> RemoveAsync(Guid providerId, Guid actorId, CancellationToken ct)
    {
        string? oldKey;
        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            oldKey = await providers.SetProfilePhotoAsync(providerId, actorId, null, null, 0, clock.UtcNow, ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }

        if (oldKey is not null) await files.DeleteAsync(oldKey, ct).ConfigureAwait(false);
        return Result.Success();
    }
}
