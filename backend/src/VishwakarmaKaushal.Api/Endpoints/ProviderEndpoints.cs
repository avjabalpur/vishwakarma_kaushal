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
    IReadOnlyList<string>? Languages = null,
    string? AccountType = null,
    string? TeamSizeBand = null,
    bool AcceptBusinessTerms = false);

public sealed record ProviderServiceRequest(
    Guid CategoryId, string? PricingType, long? PriceMinPaise = null, long? PriceMaxPaise = null, string? Unit = null, string? Notes = null);

/// <summary>VisitFeePaise: the charge for every visit, null for free visits. WaivedAbovePaise: not charged when the work booked in the same visit costs more.</summary>
public sealed record VisitFeeRequest(long? VisitFeePaise, long? WaivedAbovePaise = null);

/// <summary>After approval: the visit charge wanted (null: free visits), the waiver amount and the reason (5-500 characters).</summary>
public sealed record VisitFeeChangeRequest(long? VisitFeePaise, long? WaivedAbovePaise = null, string? Reason = null);

public sealed record SetProviderServicesRequest(IReadOnlyList<ProviderServiceRequest>? Services);

public sealed record AvailabilityRequest(bool IsAvailable);

/// <summary>AccountType: individual or business. A business needs BusinessName, TeamSizeBand and AcceptBusinessTerms. Note: for our team.</summary>
public sealed record AccountTypeRequestBody(string? AccountType, string? BusinessName = null, string? TeamSizeBand = null,
    bool AcceptBusinessTerms = false, string? Note = null);

/// <summary>Title: what was made (3-100). Place: town or area only, never a customer's address. Year: when it was done.</summary>
public sealed record PortfolioProjectRequest(string? Title, Guid? CategoryId = null, string? Description = null, string? Place = null, int? Year = null);

public sealed record CreatedPortfolioProjectResponse(Guid Id);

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
                    b.Latitude, b.Longitude, b.ServiceRadiusKm, b.Languages, b.AccountType, b.TeamSizeBand, b.AcceptBusinessTerms), ct), http))
            .RequirePermission(Permissions.ProviderProfileManage)
            .WithSummary("Profile, city (or GPS point), travel distance, and individual or business account (business name, team size band, terms).");

        me.MapPost("/account-type-request", async Task<Results<NoContent, ProblemHttpResult>> (AccountTypeRequestBody b, ProviderOnboarding o,
                HttpContext http, CancellationToken ct) =>
                NoContentOr(await o.RequestAccountTypeAsync(new AccountTypeRequestInput(b.AccountType, b.BusinessName, b.TeamSizeBand,
                    b.AcceptBusinessTerms, b.Note), ct), http))
            .RequirePermission(Permissions.ProviderProfileManage)
            .WithSummary("Approved professionals: asks our team to switch between individual and business. One request waits at a time.");

        me.MapDelete("/account-type-request", async Task<Results<NoContent, ProblemHttpResult>> (ProviderOnboarding o, HttpContext http,
                CancellationToken ct) => NoContentOr(await o.WithdrawAccountTypeRequestAsync(ct), http))
            .RequirePermission(Permissions.ProviderProfileManage)
            .WithSummary("Withdraws the account type request still waiting for our team.");

        me.MapPut("/visit-fee", async Task<Results<NoContent, ProblemHttpResult>> (VisitFeeRequest b, ProviderOnboarding o, HttpContext http,
                CancellationToken ct) => NoContentOr(await o.SetVisitFeeAsync(new VisitFeeInput(b.VisitFeePaise, b.WaivedAbovePaise), ct), http))
            .RequirePermission(Permissions.ProviderProfileManage)
            .WithSummary("Before approval: sets the visit charge for every booking (null: free visits) and the work amount above which it is not charged (paise). After approval send a request.");

        me.MapPost("/visit-fee-request", async Task<Results<NoContent, ProblemHttpResult>> (VisitFeeChangeRequest b, ProviderOnboarding o,
                HttpContext http, CancellationToken ct) =>
                NoContentOr(await o.RequestVisitFeeAsync(new VisitFeeRequestInput(b.VisitFeePaise, b.WaivedAbovePaise, b.Reason), ct), http))
            .RequirePermission(Permissions.ProviderProfileManage)
            .WithSummary("Approved professionals: asks our team to change the visit charge, with the reason. One request waits at a time.");

        me.MapDelete("/visit-fee-request", async Task<Results<NoContent, ProblemHttpResult>> (ProviderOnboarding o, HttpContext http,
                CancellationToken ct) => NoContentOr(await o.WithdrawVisitFeeRequestAsync(ct), http))
            .RequirePermission(Permissions.ProviderProfileManage)
            .WithSummary("Withdraws the visit charge request still waiting for our team.");

        me.MapPut("/services", async Task<Results<NoContent, ProblemHttpResult>> (SetProviderServicesRequest b, ProviderOnboarding o, HttpContext http, CancellationToken ct) =>
                NoContentOr(await o.SetServicesAsync(b.Services?.Select(s => s is null ? null! : new ServiceInput(s.CategoryId, s.PricingType, s.PriceMinPaise,
                    s.PriceMaxPaise, s.Unit, s.Notes)).ToList(), ct), http))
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

        api.MapGet("/providers/search", (Guid categoryId, Guid regionId, string? search, string? sort, string? dir, int? page, int? pageSize,
                PaginationPolicy paging, ProviderSearch providerSearch, CancellationToken ct) =>
                providerSearch.SearchAsync(categoryId, regionId, ListSorts.ProviderResults.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .WithTags("Providers")
            .AllowAnonymous()
            .WithSummary("Approved professionals for a service or trade (categoryId) in a live city (regionId), a page at a time. "
                + "PM Vishwakarma confirmed first, then rating and distance. Empty when the city or service is not available. "
                + "search: name or business name; sort: rating, price, distance, experience or jobs, dir: asc or desc.");

        api.MapGet("/providers/featured", (ProviderSearch providerSearch, CancellationToken ct) => providerSearch.GetFeaturedAsync(ct))
            .WithTags("Providers")
            .AllowAnonymous()
            .WithSummary("Up to 4 approved professionals who can be booked now, best rated first, for the home page. Empty when there are none.");

        api.MapGet("/provider-services/{id:guid}", async Task<Results<Ok<ProviderSearchItem>, ProblemHttpResult>> (Guid id,
                ProviderSearch search, HttpContext http, CancellationToken ct) =>
            {
                var result = await search.GetServiceAsync(id, ct);
                return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);
            })
            .WithTags("Providers")
            .AllowAnonymous()
            .WithSummary("One professional's service with its price, while it can be booked (for the booking page).");

        // Portfolio: the professional's past work, on their public page.
        var portfolio = me.MapGroup("/portfolio").WithTags("Portfolio").RequirePermission(Permissions.ProviderProfileManage);

        portfolio.MapGet("", async Task<Results<Ok<IReadOnlyList<PortfolioProject>>, ProblemHttpResult>> (ProviderPortfolio p, HttpContext http,
                CancellationToken ct) =>
            {
                var result = await p.ListOwnAsync(ct);
                return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);
            })
            .WithSummary("Your portfolio projects, newest first, with photos (hidden ones show the reason).");

        portfolio.MapPost("", async Task<Results<Ok<CreatedPortfolioProjectResponse>, ProblemHttpResult>> (PortfolioProjectRequest b,
                ProviderPortfolio p, HttpContext http, CancellationToken ct) =>
            {
                var result = await p.CreateAsync(new PortfolioProjectInput(b.Title, b.CategoryId, b.Description, b.Place, b.Year), ct);
                return result.IsSuccess ? TypedResults.Ok(new CreatedPortfolioProjectResponse(result.Value)) : result.Error!.ToProblem(http);
            })
            .WithSummary("Adds a project (up to 20). It is shown on your public page at once; add photos next.");

        portfolio.MapPut("/{projectId:guid}", async Task<Results<NoContent, ProblemHttpResult>> (Guid projectId, PortfolioProjectRequest b,
                ProviderPortfolio p, HttpContext http, CancellationToken ct) =>
                NoContentOr(await p.UpdateAsync(projectId, new PortfolioProjectInput(b.Title, b.CategoryId, b.Description, b.Place, b.Year), ct), http))
            .WithSummary("Edits a project's details.");

        portfolio.MapDelete("/{projectId:guid}", async Task<Results<NoContent, ProblemHttpResult>> (Guid projectId, ProviderPortfolio p,
                HttpContext http, CancellationToken ct) => NoContentOr(await p.DeleteAsync(projectId, ct), http))
            .WithSummary("Deletes a project and its photos.");

        portfolio.MapPost("/{projectId:guid}/photos", AddPortfolioPhotoAsync)
            .DisableAntiforgery() // cookie requests are protected by the X-VK-Client header check instead
            .WithMetadata(new RequestSizeLimitAttribute(FileRules.MaxPhotoBytes + 64 * 1024))
            .WithSummary("Adds a photo (multipart: file, optional caption; JPG, PNG or WebP up to 5 MB; up to 6 per project). "
                + "Location and camera details are removed.");

        portfolio.MapDelete("/{projectId:guid}/photos/{fileId:guid}", async Task<Results<NoContent, ProblemHttpResult>> (Guid projectId,
                Guid fileId, ProviderPortfolio p, HttpContext http, CancellationToken ct) =>
                NoContentOr(await p.RemovePhotoAsync(projectId, fileId, ct), http))
            .WithSummary("Removes a photo from a project.");

        api.MapGet("/providers/{id:guid}/profile", async Task<Results<Ok<PublicProviderProfile>, ProblemHttpResult>> (Guid id,
                ProviderPortfolio p, HttpContext http, CancellationToken ct) =>
            {
                var result = await p.GetPublicProfileAsync(id, ct);
                return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);
            })
            .WithTags("Providers")
            .AllowAnonymous()
            .WithSummary("An approved professional's public page: profile, services and prices, and published portfolio. "
                + "No phone number or address.");

        api.MapGet("/providers/{id:guid}/portfolio/{fileId:guid}", OpenPortfolioPhotoAsync)
            .WithTags("Providers")
            .AllowAnonymous()
            .WithSummary("A portfolio photo. Public for published projects of approved professionals; otherwise only for them and admins.");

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

    private static async Task<Results<NoContent, ProblemHttpResult>> AddPortfolioPhotoAsync(Guid projectId, [FromForm] string? caption,
        IFormFile? file, ProviderPortfolio p, HttpContext http, CancellationToken ct)
    {
        await using var stream = file?.OpenReadStream();
        return NoContentOr(await p.AddPhotoAsync(projectId, stream, file?.Length ?? 0, caption, ct), http);
    }

    private static async Task<Results<FileStreamHttpResult, ProblemHttpResult>> OpenPortfolioPhotoAsync(Guid id, Guid fileId, ProviderPortfolio p,
        HttpContext http, CancellationToken ct)
    {
        var canSeeAll = await http.HasPermissionAsync(Permissions.ProvidersManage) || await http.HasPermissionAsync(Permissions.UsersView);
        var result = await p.OpenPhotoAsync(id, fileId, canSeeAll, ct);
        if (result.IsFailure) return result.Error!.ToProblem(http);
        // A photo never changes (a new upload gets a new id), so public ones can be cached for long.
        http.Response.Headers.CacheControl = result.Value.Public ? "public, max-age=86400" : "private, no-store";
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
