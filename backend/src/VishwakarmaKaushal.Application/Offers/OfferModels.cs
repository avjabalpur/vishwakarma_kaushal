using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Offers;

public static class DiscountKinds
{
    public const string Percent = "percent";
    public const string Flat = "flat";
}

/// <summary>
/// A welcome offer: a discount on a new customer's first bookings, paid by the platform. A new booking keeps the best
/// usable offer and the discount is worked out on the final total at completion. Optional limits: one service or
/// trade, one city, days after sign-up, a minimum booking amount.
/// </summary>
public sealed record AdminOffer(
    Guid Id,
    string NameEn,
    string? NameHi,
    string DiscountKind,
    int? PercentOff,
    long? FlatOffPaise,
    long? MaxDiscountPaise,
    long MinBookingPaise,
    int FirstBookings,
    int? ValidDaysAfterSignup,
    Guid? CategoryId,
    string? CategoryNameEn,
    string? CategoryNameHi,
    Guid? RegionId,
    string? RegionNameEn,
    string? RegionNameHi,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    bool IsActive,
    DateTimeOffset UpdatedAt,
    string? UpdatedByName);

public sealed record OfferInput(
    string? NameEn,
    string? NameHi,
    string? DiscountKind,
    int? PercentOff,
    long? FlatOffPaise,
    long? MaxDiscountPaise,
    long? MinBookingPaise,
    int? FirstBookings,
    int? ValidDaysAfterSignup,
    Guid? CategoryId,
    Guid? RegionId,
    DateTimeOffset? StartsAt,
    DateTimeOffset? EndsAt,
    bool? IsActive);

public static class OfferErrors
{
    public static readonly Error NotFound = Error.NotFound("offers.not_found", "Offer not found.");

    public static readonly Error Invalid = Error.Validation(
        "offers.invalid",
        "Enter a name, a percent (1-100) or a flat amount, first bookings 1-10, days after sign-up 1-365, and an end after the start.");

    public static readonly Error UnknownCategory = Error.Validation("offers.unknown_category", "Choose an active service or trade.");

    public static readonly Error UnknownCity = Error.Validation("offers.unknown_city", "Choose a city.");
}

public interface IOfferRepository
{
    Task<IReadOnlyList<AdminOffer>> ListAsync(CancellationToken ct);

    Task<AdminOffer?> GetAsync(Guid id, CancellationToken ct);

    Task<bool> CategoryExistsAsync(Guid id, CancellationToken ct);

    Task<bool> CityExistsAsync(Guid id, CancellationToken ct);

    Task CreateAsync(Guid id, OfferInput input, Guid adminId, CancellationToken ct);

    Task UpdateAsync(Guid id, OfferInput input, Guid adminId, CancellationToken ct);
}
