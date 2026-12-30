using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Providers;

/// <summary>
/// A professional in search results, with the matching service they offer (the lowest-priced one when the search is
/// for a whole trade). No phone number or exact address: those are shared only after a booking is confirmed.
/// </summary>
public sealed record ProviderSearchItem(
    Guid Id,
    string DisplayName,
    string? BusinessName,
    Guid? PhotoId,
    int? ExperienceYears,
    decimal RatingAvg,
    int RatingCount,
    int CompletedJobsCount,
    double DistanceKm,
    bool PmVishwakarma,
    Guid ServiceId,
    string ServiceNameEn,
    string ServiceNameHi,
    string PricingType,
    long? PriceMinPaise,
    long? PriceMaxPaise,
    string? Unit,
    long? VisitFeeWaivedAbovePaise,
    Guid ProviderServiceId,
    string AccountType = "individual",
    string? TeamSizeBand = null,
    long? VisitFeePaise = null);

/// <summary>
/// CityLive: the city is open to customers. ServiceOffered: the service (or one of the trade's services) is offered in
/// that city. Items are empty when either is false.
/// </summary>
public sealed record ProviderSearchResult(bool CityLive, bool ServiceOffered, int Total, IReadOnlyList<ProviderSearchItem> Items, int Page, int PageSize);

/// <summary>A professional on the home page: how search shows them (distance 0), and their city.</summary>
public sealed record FeaturedProvider(ProviderSearchItem Provider, string CityNameEn, string CityNameHi);

public interface IProviderSearchRepository
{
    /// <summary>(CityLive, ServiceOffered) for the city and the service or trade.</summary>
    Task<(bool CityLive, bool ServiceOffered)> GetAvailabilityAsync(Guid categoryId, Guid cityId, CancellationToken ct);

    Task<(int Total, IReadOnlyList<ProviderSearchItem> Items)> SearchAsync(Guid categoryId, Guid cityId, ListQuery list, int offset, int limit,
        CancellationToken ct);

    /// <summary>The best rated professionals who can be booked, each with their lowest-priced service in their own live city.</summary>
    Task<IReadOnlyList<FeaturedProvider>> GetFeaturedAsync(int limit, CancellationToken ct);

    /// <summary>One professional's service as search shows it (distance 0), while it can be booked; null otherwise.</summary>
    Task<ProviderSearchItem?> GetServiceAsync(Guid providerServiceId, CancellationToken ct);
}

/// <summary>
/// Public provider search for a service or trade in a city: approved, available professionals whose travel distance
/// covers the city centre. Order: PM Vishwakarma confirmed first, then rating, number of ratings and distance, unless the
/// visitor sorts by rating, price, distance, experience or completed jobs. The search narrows by name or business name.
/// </summary>
public sealed class ProviderSearch(IProviderSearchRepository repository)
{
    public async Task<ProviderSearchResult> SearchAsync(Guid categoryId, Guid cityId, ListQuery list, PageRequest page, CancellationToken ct)
    {
        var (cityLive, serviceOffered) = await repository.GetAvailabilityAsync(categoryId, cityId, ct).ConfigureAwait(false);
        if (!cityLive || !serviceOffered) return new ProviderSearchResult(cityLive, serviceOffered, 0, [], page.Page, page.PageSize);

        var (total, items) = await repository.SearchAsync(categoryId, cityId, list, page.Skip, page.PageSize, ct).ConfigureAwait(false);
        return new ProviderSearchResult(true, true, total, items, page.Page, page.PageSize);
    }

    private const int FeaturedCount = 4;

    /// <summary>Real professionals for the home page; empty until some can be booked.</summary>
    public Task<IReadOnlyList<FeaturedProvider>> GetFeaturedAsync(CancellationToken ct) => repository.GetFeaturedAsync(FeaturedCount, ct);

    /// <summary>The professional and price shown on the booking page.</summary>
    public async Task<Result<ProviderSearchItem>> GetServiceAsync(Guid providerServiceId, CancellationToken ct) =>
        await repository.GetServiceAsync(providerServiceId, ct).ConfigureAwait(false) is { } item ? item : NotBookable;

    public static readonly Error NotBookable =
        Error.NotFound("provider.service_not_bookable", "This professional's service is not available for booking.");
}
