namespace VishwakarmaKaushal.Application.Catalog;

/// <summary>An active trade (ParentId null) or service, with names in both languages.</summary>
public sealed record CategoryItem(Guid Id, Guid? ParentId, string Slug, string? Icon, int SortOrder, string NameEn, string NameHi);

/// <summary>An active state or city. Cities carry their centre point (used for distance search).</summary>
public sealed record RegionItem(Guid Id, Guid? ParentId, string Kind, string Slug, string NameEn, string NameHi, double? Latitude, double? Longitude);

public interface ICatalogRepository
{
    Task<IReadOnlyList<CategoryItem>> GetActiveCategoriesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<RegionItem>> GetActiveRegionsAsync(CancellationToken cancellationToken);
}

/// <summary>Public reference data: what services exist and where the platform is available.</summary>
public sealed class CatalogQueries(ICatalogRepository repository)
{
    public Task<IReadOnlyList<CategoryItem>> GetCategoriesAsync(CancellationToken ct) => repository.GetActiveCategoriesAsync(ct);

    public Task<IReadOnlyList<RegionItem>> GetRegionsAsync(CancellationToken ct) => repository.GetActiveRegionsAsync(ct);
}
