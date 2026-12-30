using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Addresses;
using VishwakarmaKaushal.Application.Customers;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>PreferredLocale "en" or "hi". HomeRegionId: a live city, or null when the customer's city is not served yet.</summary>
public sealed record CustomerOnboardingRequest(string? DisplayName, string? PreferredLocale, Guid? HomeRegionId, bool AcceptTerms);

/// <summary>RegionId: a live city. Latitude/Longitude: optional GPS point (both or neither).</summary>
public sealed record AddressRequest(
    string? Label,
    string? Line1,
    string? Line2 = null,
    string? Landmark = null,
    string? Locality = null,
    string? Pincode = null,
    Guid? RegionId = null,
    double? Latitude = null,
    double? Longitude = null,
    bool IsDefault = false);

public sealed record CreatedAddressResponse(Guid Id);

/// <summary>RegionId: a live city.</summary>
public sealed record HomeCityRequest(Guid RegionId);

/// <summary>Customer onboarding, saved addresses and welcome offers. All "me"-scoped.</summary>
internal static class CustomerEndpoints
{
    public static RouteGroupBuilder MapCustomerEndpoints(this RouteGroupBuilder api)
    {
        var me = api.MapGroup("/me").WithTags("Customers").RequireAuthorization();

        me.MapPost("/onboarding", async Task<Results<NoContent, ProblemHttpResult>> (CustomerOnboardingRequest b, CustomerOnboarding o,
                HttpContext http, CancellationToken ct) =>
                NoContentOr(await o.CompleteAsync(new CustomerOnboardingInput(b.DisplayName, b.PreferredLocale, b.HomeRegionId, b.AcceptTerms), ct), http))
            .WithSummary("Finishes customer onboarding: name, language, city and acceptance of the terms and privacy policy.");

        me.MapPut("/home-city", async Task<Results<NoContent, ProblemHttpResult>> (HomeCityRequest b, CustomerOnboarding o, HttpContext http,
                CancellationToken ct) =>
                NoContentOr(await o.SetHomeCityAsync(b.RegionId, ct), http))
            .WithSummary("Saves the city the signed-in user browses services in (chosen on the services page).");

        me.MapGet("/offers", (CustomerOnboarding o, CancellationToken ct) => o.GetWelcomeOffersAsync(ct))
            .WithSummary("Welcome offers the signed-in customer can use now (a new booking keeps the best usable one).");

        me.MapGet("/addresses", (AddressBook a, CancellationToken ct) => a.ListAsync(ct))
            .WithSummary("Saved addresses, the default first.");

        me.MapPost("/addresses", async Task<Results<Ok<CreatedAddressResponse>, ProblemHttpResult>> (AddressRequest b, AddressBook a,
                HttpContext http, CancellationToken ct) =>
            {
                var result = await a.CreateAsync(ToInput(b), ct).ConfigureAwait(false);
                return result.IsSuccess ? TypedResults.Ok(new CreatedAddressResponse(result.Value)) : result.Error!.ToProblem(http);
            })
            .WithSummary("Adds an address (up to 10). The first one becomes the default.");

        me.MapPut("/addresses/{id:guid}", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, AddressRequest b, AddressBook a,
                HttpContext http, CancellationToken ct) =>
                NoContentOr(await a.UpdateAsync(id, ToInput(b), ct), http))
            .WithSummary("Changes one of your addresses.");

        me.MapDelete("/addresses/{id:guid}", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, AddressBook a, HttpContext http,
                CancellationToken ct) =>
                NoContentOr(await a.DeleteAsync(id, ct), http))
            .WithSummary("Removes one of your addresses. If it was the default, the newest other address becomes the default.");

        return api;
    }

    private static AddressInput ToInput(AddressRequest b) =>
        new(b.Label, b.Line1, b.Line2, b.Landmark, b.Locality, b.Pincode, b.RegionId, b.Latitude, b.Longitude, b.IsDefault);
}
