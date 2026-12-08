using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Offers;

/// <summary>Admin list and changes of welcome offers (audited as entity_type "offer").</summary>
public sealed class OfferCommands(
    IOfferRepository offers,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    public Task<IReadOnlyList<AdminOffer>> ListAsync(CancellationToken ct) => offers.ListAsync(ct);

    public async Task<Result<Guid>> CreateAsync(OfferInput input, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var checkedInput = await ValidateAsync(input, ct).ConfigureAwait(false);
        if (checkedInput.IsFailure) return checkedInput.Error!;

        var id = Guid.CreateVersion7(clock.UtcNow);
        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await offers.CreateAsync(id, checkedInput.Value, adminId, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "offer.created", "offer", id, checkedInput.Value), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return id;
    }

    public async Task<Result> UpdateAsync(Guid id, OfferInput input, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var existing = await offers.GetAsync(id, ct).ConfigureAwait(false);
        if (existing is null) return OfferErrors.NotFound;

        var checkedInput = await ValidateAsync(input, ct).ConfigureAwait(false);
        if (checkedInput.IsFailure) return checkedInput.Error!;

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await offers.UpdateAsync(id, checkedInput.Value, adminId, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "offer.updated", "offer", id, new { Old = existing, New = checkedInput.Value }), ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private async Task<Result<OfferInput>> ValidateAsync(OfferInput input, CancellationToken ct)
    {
        ArgumentNullException.ThrowIfNull(input);
        var percent = input.DiscountKind == DiscountKinds.Percent;
        var clean = input with
        {
            NameEn = input.NameEn?.Trim(),
            NameHi = string.IsNullOrWhiteSpace(input.NameHi) ? null : input.NameHi.Trim(),
            PercentOff = percent ? input.PercentOff : null,
            FlatOffPaise = percent ? null : input.FlatOffPaise,
            MaxDiscountPaise = percent ? input.MaxDiscountPaise : null,
            MinBookingPaise = input.MinBookingPaise ?? 0,
            FirstBookings = input.FirstBookings ?? 1,
            StartsAt = input.StartsAt?.ToUniversalTime(),
            EndsAt = input.EndsAt?.ToUniversalTime(),
            IsActive = input.IsActive ?? false,
        };

        var valid = clean.NameEn is { Length: >= 1 and <= 120 }
            && clean.NameHi is null or { Length: <= 120 }
            && clean.DiscountKind is DiscountKinds.Percent or DiscountKinds.Flat
            && (percent ? clean.PercentOff is >= 1 and <= 100 : clean.FlatOffPaise is >= 100 and <= 10_000_000)
            && clean.MaxDiscountPaise is null or (>= 100 and <= 10_000_000)
            && clean.MinBookingPaise is >= 0 and <= 100_000_000
            && clean.FirstBookings is >= 1 and <= 10
            && clean.ValidDaysAfterSignup is null or (>= 1 and <= 365)
            && (clean.StartsAt is null || clean.EndsAt is null || clean.StartsAt < clean.EndsAt);
        if (!valid) return OfferErrors.Invalid;

        if (clean.CategoryId is { } category && !await offers.CategoryExistsAsync(category, ct).ConfigureAwait(false))
        {
            return OfferErrors.UnknownCategory;
        }

        if (clean.RegionId is { } city && !await offers.CityExistsAsync(city, ct).ConfigureAwait(false))
        {
            return OfferErrors.UnknownCity;
        }

        return clean;
    }
}
