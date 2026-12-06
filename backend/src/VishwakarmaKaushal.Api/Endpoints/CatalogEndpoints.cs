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

        api.MapGet("/regions", (string? audience, CatalogQueries q, CancellationToken ct) => q.GetRegionsAsync(audience, ct))
            .WithTags("Catalog")
            .AllowAnonymous()
            .WithSummary("Cities we operate in, with their states. audience=providers: open for registration (onboarding or live); otherwise live for customers.");

        return api;
    }
}
