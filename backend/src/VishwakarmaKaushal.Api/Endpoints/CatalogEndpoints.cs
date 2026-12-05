using VishwakarmaKaushal.Application.Catalog;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>Public reference data (no sign-in): service categories and available regions.</summary>
internal static class CatalogEndpoints
{
    public static RouteGroupBuilder MapCatalogEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/categories", (CatalogQueries q, CancellationToken ct) => q.GetCategoriesAsync(ct))
            .WithTags("Catalog")
            .AllowAnonymous()
            .WithSummary("Active trades and services, with English and Hindi names.");

        api.MapGet("/regions", (CatalogQueries q, CancellationToken ct) => q.GetRegionsAsync(ct))
            .WithTags("Catalog")
            .AllowAnonymous()
            .WithSummary("Active states and cities, with English and Hindi names; cities include their centre point.");

        return api;
    }
}
