namespace VishwakarmaKaushal.Application.Catalog;

/// <summary>An active trade (ParentId null) or service, with names in both languages.</summary>
public sealed record CategoryItem(Guid Id, Guid? ParentId, string Slug, string? Icon, int SortOrder, string NameEn, string NameHi);

/// <summary>An offered city or its state. Cities carry their centre point (used for distance search).</summary>
public sealed record RegionItem(Guid Id, Guid? ParentId, string Kind, string Slug, string NameEn, string NameHi, double? Latitude, double? Longitude);

public interface ICatalogRepository
{
    /// <summary>
    /// Active trades and services. With <paramref name="cityId"/>: only the services offered in that city (and their
    /// trades), and nothing when the city's status is not one of <paramref name="statuses"/>.
    /// </summary>
    Task<IReadOnlyList<CategoryItem>> GetActiveCategoriesAsync(Guid? cityId, IReadOnlyCollection<string> statuses, CancellationToken cancellationToken);

    /// <summary>Cities with one of <paramref name="statuses"/>, plus the states that contain them.</summary>
    Task<IReadOnlyList<RegionItem>> GetOfferedRegionsAsync(IReadOnlyCollection<string> statuses, CancellationToken cancellationToken);
}

/// <summary>Public reference data: what services exist and where the platform is available.</summary>
public sealed class CatalogQueries(ICatalogRepository repository)
{
    /// <summary>
    /// All active services, or with <paramref name="regionId"/> the services offered in that city. The audience works as
    /// for <see cref="GetRegionsAsync"/>: a city that is not open to that audience offers nothing.
    /// </summary>
    public Task<IReadOnlyList<CategoryItem>> GetCategoriesAsync(Guid? regionId, string? audience, CancellationToken ct) =>
        repository.GetActiveCategoriesAsync(regionId, StatusesFor(audience), ct);

    /// <summary>
    /// "providers": cities open for registration (onboarding or live). Anything else, including no value: cities live
    /// for customers. Hidden cities are never listed.
    /// </summary>
    public Task<IReadOnlyList<RegionItem>> GetRegionsAsync(string? audience, CancellationToken ct) =>
        repository.GetOfferedRegionsAsync(StatusesFor(audience), ct);

    private static string[] StatusesFor(string? audience) =>
        string.Equals(audience, "providers", StringComparison.OrdinalIgnoreCase) ? ["onboarding", "live"] : ["live"];
}
