namespace VishwakarmaKaushal.Application.Catalog;

/// <summary>An active trade (ParentId null) or service, with names in both languages.</summary>
public sealed record CategoryItem(Guid Id, Guid? ParentId, string Slug, string? Icon, int SortOrder, string NameEn, string NameHi);

/// <summary>An offered city or its state. Cities carry their centre point (used for distance search).</summary>
public sealed record RegionItem(Guid Id, Guid? ParentId, string Kind, string Slug, string NameEn, string NameHi, double? Latitude, double? Longitude);

public interface ICatalogRepository
{
    Task<IReadOnlyList<CategoryItem>> GetActiveCategoriesAsync(CancellationToken cancellationToken);

    /// <summary>Cities with one of <paramref name="statuses"/>, plus the states that contain them.</summary>
    Task<IReadOnlyList<RegionItem>> GetOfferedRegionsAsync(IReadOnlyCollection<string> statuses, CancellationToken cancellationToken);
}

/// <summary>Public reference data: what services exist and where the platform is available.</summary>
public sealed class CatalogQueries(ICatalogRepository repository)
{
    public Task<IReadOnlyList<CategoryItem>> GetCategoriesAsync(CancellationToken ct) => repository.GetActiveCategoriesAsync(ct);

    /// <summary>
    /// "providers": cities open for registration (onboarding or live). Anything else, including no value: cities live
    /// for customers. Hidden cities are never listed.
    /// </summary>
    public Task<IReadOnlyList<RegionItem>> GetRegionsAsync(string? audience, CancellationToken ct) =>
        repository.GetOfferedRegionsAsync(
            string.Equals(audience, "providers", StringComparison.OrdinalIgnoreCase) ? ["onboarding", "live"] : ["live"], ct);
}
