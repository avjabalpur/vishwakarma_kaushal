using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Announcements;

/// <summary>Admin changes to announcements. Every change is audited (entity_type "announcement").</summary>
public sealed class AnnouncementCommands(
    IAnnouncementRepository repository,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    public async Task<Result<Guid>> CreateAsync(AnnouncementInput input, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var clean = await ValidateAsync(input, ct).ConfigureAwait(false);
        if (clean.IsFailure) return clean.Error!;

        var id = Guid.CreateVersion7(clock.UtcNow);
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.CreateAsync(id, clean.Value, adminId, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "announcement.created", "announcement", id, clean.Value), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return id;
    }

    public async Task<Result> UpdateAsync(Guid id, AnnouncementInput input, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var existing = await repository.GetAsync(id, ct).ConfigureAwait(false);
        if (existing is null) return AnnouncementErrors.NotFound;

        var clean = await ValidateAsync(input, ct).ConfigureAwait(false);
        if (clean.IsFailure) return clean.Error!;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.UpdateAsync(id, clean.Value, adminId, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "announcement.updated", "announcement", id, new
        {
            Old = existing with { UpdatedByName = null },
            New = clean.Value,
        }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Trims the texts (empty becomes null) and checks every rule; the cleaned input on success.</summary>
    private async Task<Result<AnnouncementInput>> ValidateAsync(AnnouncementInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var clean = input with
        {
            TitleEn = Clean(input.TitleEn),
            TitleHi = Clean(input.TitleHi),
            BodyEn = Clean(input.BodyEn),
            BodyHi = Clean(input.BodyHi),
            LinkPath = Clean(input.LinkPath),
            LinkLabelEn = Clean(input.LinkLabelEn),
            LinkLabelHi = Clean(input.LinkLabelHi),
            Tone = input.Tone ?? "info",
            Audience = input.Audience ?? AnnouncementAudiences.Everyone,
            StartsAt = input.StartsAt?.ToUniversalTime(),
            EndsAt = input.EndsAt?.ToUniversalTime(),
            Priority = input.Priority ?? 0,
            IsDismissible = input.IsDismissible ?? true,
            IsActive = input.IsActive ?? true,
        };

        var valid = clean.TitleEn is { Length: <= 120 }
            && clean.TitleHi is null or { Length: <= 120 }
            && clean.BodyEn is null or { Length: <= 500 }
            && clean.BodyHi is null or { Length: <= 500 }
            && (clean.LinkPath is null || SitePaths.IsInternal(clean.LinkPath))
            && clean.LinkLabelEn is null or { Length: <= 40 }
            && clean.LinkLabelHi is null or { Length: <= 40 }
            && (clean.LinkPath is not null || (clean.LinkLabelEn is null && clean.LinkLabelHi is null))
            && AnnouncementTones.All.Contains(clean.Tone)
            && AnnouncementAudiences.All.Contains(clean.Audience)
            && clean.Priority is >= 0 and <= 100
            && (clean.StartsAt is null || clean.EndsAt is null || clean.StartsAt < clean.EndsAt);
        if (!valid) return AnnouncementErrors.Invalid;

        if (clean.RegionId is { } regionId && !await repository.CityExistsAsync(regionId, ct).ConfigureAwait(false))
        {
            return AnnouncementErrors.UnknownCity;
        }

        return clean;
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
