using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Providers;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

public sealed record StartProviderRequest(string? DisplayName);

public sealed record ProviderProfileRequest(
    string? DisplayName,
    string? BusinessName = null,
    string? Bio = null,
    int? ExperienceYears = null,
    Guid? BaseRegionId = null,
    double? Latitude = null,
    double? Longitude = null,
    int? ServiceRadiusKm = null,
    IReadOnlyList<string>? Languages = null);

public sealed record ProviderServiceRequest(
    Guid CategoryId, string? PricingType, long? PriceMinPaise = null, long? PriceMaxPaise = null, string? Unit = null, string? Notes = null,
    long? VisitFeeWaivedAbovePaise = null);

public sealed record SetProviderServicesRequest(IReadOnlyList<ProviderServiceRequest>? Services);

public sealed record AvailabilityRequest(bool IsAvailable);

public sealed record CommunityRequest(
    string? SubCommunity, string? SamajName = null, string? SamajCity = null, string? ReferenceName = null, string? ReferencePhone = null);

/// <summary>
/// The signed-in user's own professional registration ("/me/provider"). Starting needs only a signed-in account;
/// everything after that needs the provider permissions the start grants.
/// </summary>
internal static class ProviderEndpoints
{
    public static RouteGroupBuilder MapProviderEndpoints(this RouteGroupBuilder api)
    {
        var me = api.MapGroup("/me/provider").WithTags("Provider onboarding");

        me.MapGet("/onboarding", (ProviderOnboarding o, CancellationToken ct) => o.GetStateAsync(ct))
            .RequireAuthorization()
            .WithSummary("Registration progress: profile, services, community details, documents and application status.");

        me.MapPost("/start", async Task<Results<NoContent, ProblemHttpResult>> (StartProviderRequest body, ProviderOnboarding o, HttpContext http, CancellationToken ct) =>
                NoContentOr(await o.StartAsync(body.DisplayName, ct), http))
            .RequireAuthorization()
            .WithSummary("Starts professional registration: creates the profile and a draft application, grants the provider role.");

        me.MapPut("/profile", async Task<Results<NoContent, ProblemHttpResult>> (ProviderProfileRequest b, ProviderOnboarding o, HttpContext http, CancellationToken ct) =>
                NoContentOr(await o.UpdateProfileAsync(new ProfileInput(b.DisplayName, b.BusinessName, b.Bio, b.ExperienceYears, b.BaseRegionId,
                    b.Latitude, b.Longitude, b.ServiceRadiusKm, b.Languages), ct), http))
            .RequirePermission(Permissions.ProviderProfileManage)
            .WithSummary("Profile, city (or GPS point) and travel distance.");

        me.MapPut("/services", async Task<Results<NoContent, ProblemHttpResult>> (SetProviderServicesRequest b, ProviderOnboarding o, HttpContext http, CancellationToken ct) =>
                NoContentOr(await o.SetServicesAsync(b.Services?.Select(s => new ServiceInput(s.CategoryId, s.PricingType, s.PriceMinPaise,
                    s.PriceMaxPaise, s.Unit, s.Notes, s.VisitFeeWaivedAbovePaise)).ToList(), ct), http))
            .RequirePermission(Permissions.ProviderProfileManage)
            .WithSummary("Replaces the offered services and prices (amounts in paise). Services left out are deactivated.");

        me.MapGet("/dashboard", async Task<Results<Ok<ProviderDashboard>, ProblemHttpResult>> (ProviderPanel p, HttpContext http, CancellationToken ct) =>
                Respond(await p.GetDashboardAsync(ct), http))
            .RequirePermission(Permissions.ProviderProfileManage)
            .WithTags("Provider panel")
            .WithSummary("Profile, rating and work counts for the provider's dashboard.");

        me.MapPut("/availability", async Task<Results<NoContent, ProblemHttpResult>> (AvailabilityRequest b, ProviderPanel p, HttpContext http, CancellationToken ct) =>
                NoContentOr(await p.SetAvailabilityAsync(b.IsAvailable, ct), http))
            .RequirePermission(Permissions.ProviderProfileManage)
            .WithTags("Provider panel")
            .WithSummary("Pauses or resumes new work. Only approved providers; paused providers are hidden from search.");

        me.MapPut("/application/community", async Task<Results<NoContent, ProblemHttpResult>> (CommunityRequest b, ProviderOnboarding o, HttpContext http, CancellationToken ct) =>
                NoContentOr(await o.SaveCommunityAsync(new CommunityInput(b.SubCommunity, b.SamajName, b.SamajCity, b.ReferenceName, b.ReferencePhone), ct), http))
            .RequirePermission(Permissions.VerificationApply);

        me.MapPost("/application/documents", UploadDocumentAsync)
            .RequirePermission(Permissions.VerificationApply)
            .DisableAntiforgery() // cookie requests are protected by the X-VK-Client header check instead
            .WithMetadata(new RequestSizeLimitAttribute(FileRules.MaxDocumentBytes + 64 * 1024))
            .WithSummary("Uploads one verification document (multipart: evidenceType, consent=true, file). Replaces an earlier file of the same type.");

        me.MapGet("/application/documents/{id:guid}", OpenDocumentAsync)
            .RequirePermission(Permissions.VerificationApply)
            .WithSummary("Your own uploaded document (for preview).");

        me.MapDelete("/application/documents/{id:guid}", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, ProviderOnboarding o, HttpContext http, CancellationToken ct) =>
                NoContentOr(await o.DeleteDocumentAsync(id, ct), http))
            .RequirePermission(Permissions.VerificationApply);

        me.MapPost("/application/submit", async Task<Results<NoContent, ProblemHttpResult>> (ProviderOnboarding o, HttpContext http, CancellationToken ct) =>
                NoContentOr(await o.SubmitAsync(ct), http))
            .RequirePermission(Permissions.VerificationApply)
            .WithSummary("Sends the application to the review team.");

        me.MapPost("/application/reapply", async Task<Results<NoContent, ProblemHttpResult>> (ProviderOnboarding o, HttpContext http, CancellationToken ct) =>
                NoContentOr(await o.ReapplyAsync(ct), http))
            .RequirePermission(Permissions.VerificationApply)
            .WithSummary("After a rejection, opens a new application.");

        me.MapPut("/photo", UploadPhotoAsync)
            .RequirePermission(Permissions.ProviderProfileManage)
            .DisableAntiforgery() // cookie requests are protected by the X-VK-Client header check instead
            .WithMetadata(new RequestSizeLimitAttribute(FileRules.MaxPhotoBytes + 64 * 1024))
            .WithSummary("Uploads your profile photo (multipart: file; JPG, PNG or WebP up to 5 MB), replacing the old one.");

        me.MapDelete("/photo", async Task<Results<NoContent, ProblemHttpResult>> (ProviderPhoto p, HttpContext http, CancellationToken ct) =>
                NoContentOr(await p.RemoveOwnAsync(ct), http))
            .RequirePermission(Permissions.ProviderProfileManage);

        api.MapGet("/providers/search", (Guid categoryId, Guid regionId, int? page, ProviderSearch search, CancellationToken ct) =>
                search.SearchAsync(categoryId, regionId, page, ct))
            .WithTags("Providers")
            .AllowAnonymous()
            .WithSummary("Approved professionals for a service or trade (categoryId) in a live city (regionId), 20 per page. "
                + "PM Vishwakarma confirmed first, then rating and distance. Empty when the city or service is not available.");

        api.MapGet("/provider-services/{id:guid}", async Task<Results<Ok<ProviderSearchItem>, ProblemHttpResult>> (Guid id,
                ProviderSearch search, HttpContext http, CancellationToken ct) =>
            {
                var result = await search.GetServiceAsync(id, ct);
                return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);
            })
            .WithTags("Providers")
            .AllowAnonymous()
            .WithSummary("One professional's service with its price, while it can be booked (for the booking page).");

        api.MapGet("/providers/{id:guid}/photo", OpenPhotoAsync)
            .WithTags("Providers")
            .AllowAnonymous()
            .WithSummary("A provider's profile photo. Public once the provider is approved; before that only for them and reviewers.");

        return api;
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> UploadPhotoAsync(IFormFile? file, ProviderPhoto p, HttpContext http, CancellationToken ct)
    {
        await using var stream = file?.OpenReadStream();
        return NoContentOr(await p.UploadAsync(stream, file?.Length ?? 0, ct), http);
    }

    private static async Task<Results<FileStreamHttpResult, ProblemHttpResult>> OpenPhotoAsync(Guid id, ProviderPhoto p, HttpContext http, CancellationToken ct)
    {
        var canSeeAll = await http.HasPermissionAsync(Permissions.VerificationReview) || await http.HasPermissionAsync(Permissions.UsersView);
        var result = await p.OpenAsync(id, canSeeAll, ct);
        if (result.IsFailure) return result.Error!.ToProblem(http);
        // Each upload has a new id, which the website puts in the URL (?v=), so a changed photo is fetched again.
        http.Response.Headers.CacheControl = result.Value.Public ? "public, max-age=3600" : "private, no-store";
        http.Response.Headers.XContentTypeOptions = "nosniff";
        return TypedResults.File(result.Value.Content, result.Value.ContentType);
    }

    private static async Task<Results<NoContent, ProblemHttpResult>> UploadDocumentAsync(
        [FromForm] string? evidenceType, [FromForm] bool? consent, IFormFile? file, ProviderOnboarding o, HttpContext http, CancellationToken ct)
    {
        await using var stream = file?.OpenReadStream();
        return NoContentOr(await o.UploadDocumentAsync(evidenceType, stream, file?.Length ?? 0, consent == true, ct), http);
    }

    private static async Task<Results<FileStreamHttpResult, ProblemHttpResult>> OpenDocumentAsync(
        Guid id, ProviderOnboarding o, HttpContext http, CancellationToken ct)
    {
        var result = await o.OpenOwnDocumentAsync(id, ct);
        if (result.IsFailure) return result.Error!.ToProblem(http);
        http.Response.Headers.CacheControl = "private, no-store";
        return TypedResults.File(result.Value.Content, result.Value.ContentType);
    }
}
