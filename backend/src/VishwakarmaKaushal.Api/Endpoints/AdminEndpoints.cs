using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Admin;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Application.Providers;
using VishwakarmaKaushal.Domain.Common;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

public sealed record SetUserRolesRequest(IReadOnlyList<string>? Roles);

/// <summary>VisitFeePaise null: free visits. WaivedAbovePaise needs a visit charge. Reason (5-500 characters): the professional sees it.</summary>
public sealed record VisitFeeChangeAdminRequest(long? VisitFeePaise, long? WaivedAbovePaise = null, string? Reason = null);

/// <summary>Approve applies the switch; a rejection needs a reason (5-500 characters) the professional sees.</summary>
public sealed record AccountTypeRequestDecisionRequest(bool Approve, string? Reason = null);

/// <summary>AccountType: individual or business. A business needs BusinessName, TeamSizeBand and TermsConfirmed. Reason: 5-500 characters.</summary>
public sealed record AccountTypeChangeRequest(string? AccountType, string? BusinessName = null, string? TeamSizeBand = null,
    bool TermsConfirmed = false, string? Reason = null);

public sealed record CreateRoleRequest(string? Code, string? Name, string? Description = null, IReadOnlyList<string>? Permissions = null);

public sealed record SetRolePermissionsRequest(IReadOnlyList<string>? Permissions);

/// <summary>Create: Slug, NameEn and NameHi are required. Update: send only the fields to change;
/// HindiReviewed true confirms draft Hindi as it is (changing the Hindi also counts).</summary>
public sealed record CategoryRequest(
    Guid? ParentId = null, string? Slug = null, string? Icon = null, int? SortOrder = null, bool? IsActive = null, string? NameEn = null, string? NameHi = null,
    bool? HindiReviewed = null);

public sealed record CreatedIdResponse(Guid Id);

/// <summary>Create: StateId, NameEn, NameHi, Latitude and Longitude are required. Update: send only the fields to change;
/// HindiReviewed true confirms draft Hindi as it is (changing the Hindi also counts).</summary>
public sealed record CityRequest(
    Guid? StateId = null, string? NameEn = null, string? NameHi = null, double? Latitude = null, double? Longitude = null, int? ServiceRadiusKm = null,
    bool? HindiReviewed = null);

/// <summary>The professional sees this reason (5-500 characters).</summary>
public sealed record SuspendProviderRequest(string? Reason);

/// <summary>Verified true: the uploaded PM Vishwakarma certificate was checked and is genuine. False removes it.</summary>
public sealed record PmVishwakarmaRequest(bool Verified);

/// <summary>Status: received or waived. Received needs AmountPaise, Method (cash, upi, bank_transfer, cheque, other) and ReceivedOn.</summary>
public sealed record JoiningFeeRequest(string? Status, long? AmountPaise = null, string? Method = null, string? Reference = null, DateOnly? ReceivedOn = null, string? Note = null);

/// <summary>Status: sent (SentOn) or delivered (SentOn and DeliveredOn).</summary>
public sealed record WelcomeKitRequest(string? Status, DateOnly? SentOn = null, DateOnly? DeliveredOn = null, string? Note = null);

/// <summary>Create: Category (identity, community, skill), NameEn and NameHi are required. Update: send only the fields to change;
/// HindiReviewed true confirms draft Hindi as it is (changing the Hindi also counts).</summary>
public sealed record EvidenceTypeRequest(
    string? Category = null, bool? IsRequired = null, bool? IsActive = null, int? SortOrder = null,
    string? NameEn = null, string? NameHi = null, string? HelpEn = null, string? HelpHi = null, bool? HindiReviewed = null);

/// <summary>Scope: all (every active service) or selected (CategoryIds: trades and/or services, at least one).</summary>
public sealed record CityServicesRequest(string? Scope, IReadOnlyList<Guid>? CategoryIds = null);

/// <summary>hidden, onboarding (professionals can register) or live (customers too).</summary>
public sealed record CityStatusRequest(string? Status);

/// <summary>Admin panel API. Every endpoint requires a specific permission; every change is audited.</summary>
/// <summary>Reason: shown to the professional (up to 500 characters).</summary>
public sealed record HidePortfolioRequest(string? Reason);

internal static class AdminEndpoints
{
    public static RouteGroupBuilder MapAdminEndpoints(this RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin").WithTags("Admin");

        admin.MapGet("/stats", (AdminQueries q, CancellationToken ct) => q.GetStatsAsync(ct))
            .RequirePermission(Permissions.UsersView);

        // Users
        admin.MapGet("/users", (string? search, string? role, string? status, string? sort, string? dir, int? page, int? pageSize,
                PaginationPolicy paging, AdminQueries q, CancellationToken ct) =>
                q.GetUsersAsync(role, status, ListSorts.Users.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .WithSummary("Users, newest first. search: phone digits or name; sort: createdAt, name, phone or lastLogin; dir: asc or desc.")
            .RequirePermission(Permissions.UsersView);

        admin.MapGet("/users/{id:guid}", async Task<Results<Ok<AdminUserDetail>, ProblemHttpResult>> (Guid id, AdminQueries q, HttpContext http, CancellationToken ct) =>
                Respond(await q.GetUserAsync(id, ct), http))
            .RequirePermission(Permissions.UsersView);

        admin.MapPut("/users/{id:guid}/roles", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, SetUserRolesRequest body, AdminUserCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.SetRolesAsync(id, body.Roles, ct), http))
            .RequirePermission(Permissions.UsersRolesManage);

        admin.MapPost("/users/{id:guid}/block", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, AdminUserCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.BlockAsync(id, ct), http))
            .RequirePermission(Permissions.UsersStatusManage);

        admin.MapPost("/users/{id:guid}/unblock", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, AdminUserCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.UnblockAsync(id, ct), http))
            .RequirePermission(Permissions.UsersStatusManage);

        // Roles and permissions
        admin.MapGet("/roles", (AdminQueries q, CancellationToken ct) => q.GetRolesAsync(ct))
            .RequirePermission(Permissions.UsersView);

        admin.MapGet("/permissions", (AdminQueries q, CancellationToken ct) => q.GetPermissionsAsync(ct))
            .RequirePermission(Permissions.UsersView);

        admin.MapPost("/roles", async Task<Results<NoContent, ProblemHttpResult>> (CreateRoleRequest body, AdminRoleCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.CreateAsync(body.Code, body.Name, body.Description, body.Permissions, ct), http))
            .RequirePermission(Permissions.UsersRolesManage);

        admin.MapPut("/roles/{code}/permissions", async Task<Results<NoContent, ProblemHttpResult>> (string code, SetRolePermissionsRequest body, AdminRoleCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.SetPermissionsAsync(code, body.Permissions, ct), http))
            .RequirePermission(Permissions.UsersRolesManage);

        admin.MapDelete("/roles/{code}", async Task<Results<NoContent, ProblemHttpResult>> (string code, AdminRoleCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.DeleteAsync(code, ct), http))
            .RequirePermission(Permissions.UsersRolesManage);

        // Service categories
        admin.MapGet("/categories", (AdminQueries q, CancellationToken ct) => q.GetCategoriesAsync(ct))
            .RequirePermission(Permissions.CatalogManage);

        admin.MapPost("/categories", async Task<Results<Ok<CreatedIdResponse>, ProblemHttpResult>> (CategoryRequest body, AdminCategoryCommands c, HttpContext http, CancellationToken ct) =>
            {
                var result = await c.CreateAsync(ToInput(body), ct);
                return result.IsSuccess ? TypedResults.Ok(new CreatedIdResponse(result.Value)) : result.Error!.ToProblem(http);
            })
            .RequirePermission(Permissions.CatalogManage);

        admin.MapPut("/categories/{id:guid}", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, CategoryRequest body, AdminCategoryCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.UpdateAsync(id, ToInput(body), ct), http))
            .RequirePermission(Permissions.CatalogManage);

        // Professionals
        admin.MapGet("/providers", (string? search, string? status, Guid? regionId, Guid? categoryId, string? followUp, string? sort, string? dir,
                int? page, int? pageSize, PaginationPolicy paging, AdminQueries q, CancellationToken ct) =>
                q.GetProvidersAsync(new AdminProviderFilter(status, regionId, categoryId, followUp), ListSorts.Providers.Query(search, sort, dir),
                    paging.Request(page, pageSize), ct))
            .RequirePermission(Permissions.UsersView)
            .WithSummary("Professionals, newest first. search: phone digits, name or business name; followUp: fee_pending or kit_pending; "
                + "sort: createdAt, name, approvedAt or city; dir: asc or desc.");

        admin.MapGet("/providers/{id:guid}", async Task<Results<Ok<AdminProviderDetail>, ProblemHttpResult>> (Guid id, AdminQueries q, HttpContext http, CancellationToken ct) =>
                Respond(await q.GetProviderAsync(id, ct), http))
            .RequirePermission(Permissions.UsersView);

        admin.MapPost("/providers/{id:guid}/suspend", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, SuspendProviderRequest body, AdminProviderCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.SuspendAsync(id, body.Reason, ct), http))
            .RequirePermission(Permissions.ProviderSuspend)
            .WithSummary("Hides an approved professional from customers and stops new work; they are notified with the reason.");

        admin.MapPut("/providers/{id:guid}/pm-vishwakarma", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, PmVishwakarmaRequest b, AdminProviderCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.SetPmVishwakarmaAsync(id, b.Verified, ct), http))
            .RequirePermission(Permissions.VerificationReview)
            .WithSummary("Confirms (or removes) the professional's PM Vishwakarma certificate after checking the uploaded document; "
                + "confirmed professionals are shown first in search.");

        admin.MapPut("/providers/{id:guid}/account-type", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, AccountTypeChangeRequest b,
                AdminProviderCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.ChangeAccountTypeAsync(id, new AccountTypeChangeInput(b.AccountType, b.BusinessName, b.TeamSizeBand,
                    b.TermsConfirmed, b.Reason), ct), http))
            .RequirePermission(Permissions.ProvidersManage)
            .WithSummary("Switches a professional between individual and business (with business name, team size band and the owner's "
                + "acceptance of responsibility). Audited; the professional is notified with the reason.");

        admin.MapPut("/providers/{id:guid}/visit-fee", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, VisitFeeChangeAdminRequest b,
                AdminProviderCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.ChangeVisitFeeAsync(id, b.VisitFeePaise, b.WaivedAbovePaise, b.Reason, ct), http))
            .RequirePermission(Permissions.ProvidersManage)
            .WithSummary("Changes a professional's visit charge directly (paise; null: free visits), with a reason they see. Refused while a "
                + "request is waiting. Audited.");

        admin.MapGet("/account-type-requests", (string? status, string? search, string? sort, string? dir, int? page, int? pageSize,
                PaginationPolicy paging, AdminQueries q, CancellationToken ct) =>
                q.GetAccountTypeRequestsAsync(status, ListSorts.Requests.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .RequirePermission(Permissions.ProvidersManage)
            .WithSummary("Professionals' requests to switch individual/business. Default: waiting ones, oldest first; status filters. "
                + "search: name, business name or phone; sort: createdAt, decidedAt or name; dir: asc or desc.");

        admin.MapPost("/account-type-requests/{id:guid}/decision", async Task<Results<NoContent, ProblemHttpResult>> (Guid id,
                AccountTypeRequestDecisionRequest b, AdminProviderCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.DecideAccountTypeRequestAsync(id, b.Approve, b.Reason, ct), http))
            .RequirePermission(Permissions.ProvidersManage)
            .WithSummary("Approves (the switch applies) or rejects (reason required) a professional's account type request.");

        admin.MapGet("/visit-fee-requests", (string? status, string? search, string? sort, string? dir, int? page, int? pageSize,
                PaginationPolicy paging, AdminQueries q, CancellationToken ct) =>
                q.GetVisitFeeRequestsAsync(status, ListSorts.Requests.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .RequirePermission(Permissions.ProvidersManage)
            .WithSummary("Professionals' requests to change their visit charge. Default: waiting ones, oldest first; status filters. "
                + "search: name, business name or phone; sort: createdAt, decidedAt or name; dir: asc or desc.");

        admin.MapPost("/visit-fee-requests/{id:guid}/decision", async Task<Results<NoContent, ProblemHttpResult>> (Guid id,
                AccountTypeRequestDecisionRequest b, AdminProviderCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.DecideVisitFeeRequestAsync(id, b.Approve, b.Reason, ct), http))
            .RequirePermission(Permissions.ProvidersManage)
            .WithSummary("Approves (the new visit charge applies to new bookings) or rejects (reason required) a visit charge request.");

        admin.MapPost("/providers/{id:guid}/reactivate", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, AdminProviderCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.ReactivateAsync(id, ct), http))
            .RequirePermission(Permissions.ProviderSuspend);

        admin.MapDelete("/providers/{id:guid}/photo", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, ProviderPhoto p, HttpContext http, CancellationToken ct) =>
                NoContentOr(await p.RemoveByAdminAsync(id, ct), http))
            .RequirePermission(Permissions.ProvidersManage)
            .WithSummary("Removes an unsuitable profile photo; the professional is notified.");

        admin.MapGet("/providers/{id:guid}/portfolio", (Guid id, ProviderPortfolio p, CancellationToken ct) => p.ListForAdminAsync(id, ct))
            .RequirePermission(Permissions.UsersView)
            .WithSummary("The professional's portfolio projects, hidden ones included.");

        admin.MapPost("/portfolio/{projectId:guid}/hide", async Task<Results<NoContent, ProblemHttpResult>> (Guid projectId, HidePortfolioRequest b,
                ProviderPortfolio p, HttpContext http, CancellationToken ct) => NoContentOr(await p.HideAsync(projectId, b.Reason, ct), http))
            .RequirePermission(Permissions.ProvidersManage)
            .WithSummary("Hides an unsuitable portfolio project from customers; the professional is told the reason.");

        admin.MapPost("/portfolio/{projectId:guid}/restore", async Task<Results<NoContent, ProblemHttpResult>> (Guid projectId,
                ProviderPortfolio p, HttpContext http, CancellationToken ct) => NoContentOr(await p.RestoreAsync(projectId, ct), http))
            .RequirePermission(Permissions.ProvidersManage)
            .WithSummary("Shows a hidden portfolio project again.");

        admin.MapPut("/providers/{id:guid}/joining-fee", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, JoiningFeeRequest b, AdminProviderCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.RecordJoiningFeeAsync(id, new JoiningFeeInput(b.Status, b.AmountPaise, b.Method, b.Reference, b.ReceivedOn, b.Note), ct), http))
            .RequirePermission(Permissions.ProvidersManage)
            .WithSummary("Records the joining fee as received (entered by hand) or waived.");

        admin.MapDelete("/providers/{id:guid}/joining-fee", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, AdminProviderCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.ClearJoiningFeeAsync(id, ct), http))
            .RequirePermission(Permissions.ProvidersManage);

        admin.MapPut("/providers/{id:guid}/welcome-kit", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, WelcomeKitRequest b, AdminProviderCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.RecordWelcomeKitAsync(id, new WelcomeKitInput(b.Status, b.SentOn, b.DeliveredOn, b.Note), ct), http))
            .RequirePermission(Permissions.ProvidersManage);

        admin.MapDelete("/providers/{id:guid}/welcome-kit", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, AdminProviderCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.ClearWelcomeKitAsync(id, ct), http))
            .RequirePermission(Permissions.ProvidersManage);

        // Verification document types
        admin.MapGet("/evidence-types", (AdminQueries q, CancellationToken ct) => q.GetEvidenceTypesAsync(ct))
            .RequirePermission(Permissions.VerificationTypesManage)
            .WithSummary("All document types (also inactive ones) with both languages and how many documents use each.");

        admin.MapPost("/evidence-types", async Task<Results<Ok<CreatedIdResponse>, ProblemHttpResult>> (EvidenceTypeRequest b, AdminEvidenceTypeCommands c, HttpContext http, CancellationToken ct) =>
            {
                var result = await c.CreateAsync(ToInput(b), ct);
                return result.IsSuccess ? TypedResults.Ok(new CreatedIdResponse(result.Value)) : result.Error!.ToProblem(http);
            })
            .RequirePermission(Permissions.VerificationTypesManage);

        admin.MapPut("/evidence-types/{id:guid}", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, EvidenceTypeRequest b, AdminEvidenceTypeCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.UpdateAsync(id, ToInput(b), ct), http))
            .RequirePermission(Permissions.VerificationTypesManage)
            .WithSummary("Locked types (the full Aadhaar card) cannot be made optional or turned off.");

        // Locations: where the platform operates
        admin.MapGet("/regions", (AdminQueries q, CancellationToken ct) => q.GetRegionsAsync(ct))
            .RequirePermission(Permissions.CatalogManage)
            .WithSummary("States and cities with operating status, service radius and professional counts.");

        admin.MapPost("/regions/cities", async Task<Results<Ok<CreatedIdResponse>, ProblemHttpResult>> (CityRequest body, AdminRegionCommands c, HttpContext http, CancellationToken ct) =>
            {
                var result = await c.CreateCityAsync(ToInput(body), ct);
                return result.IsSuccess ? TypedResults.Ok(new CreatedIdResponse(result.Value)) : result.Error!.ToProblem(http);
            })
            .RequirePermission(Permissions.CatalogManage)
            .WithSummary("Adds a city under a state. New cities start hidden.");

        admin.MapPut("/regions/cities/{id:guid}", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, CityRequest body, AdminRegionCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.UpdateCityAsync(id, ToInput(body), ct), http))
            .RequirePermission(Permissions.CatalogManage);

        admin.MapPut("/regions/cities/{id:guid}/status", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, CityStatusRequest body, AdminRegionCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.SetStatusAsync(id, body.Status, ct), http))
            .RequirePermission(Permissions.CatalogManage)
            .WithSummary("Moving a city down never changes its professionals or bookings; they only stop appearing to new customers.");

        admin.MapGet("/regions/cities/{id:guid}/services", async Task<Results<Ok<AdminRegionServices>, ProblemHttpResult>> (Guid id, AdminQueries q, HttpContext http, CancellationToken ct) =>
                Respond(await q.GetRegionServicesAsync(id, ct), http))
            .RequirePermission(Permissions.CatalogManage)
            .WithSummary("The city's service scope and every active trade and service, with selection and professional counts.");

        admin.MapPut("/regions/cities/{id:guid}/services", async Task<Results<NoContent, ProblemHttpResult>> (Guid id, CityServicesRequest body, AdminRegionCommands c, HttpContext http, CancellationToken ct) =>
                NoContentOr(await c.SetServicesAsync(id, body.Scope, body.CategoryIds, ct), http))
            .RequirePermission(Permissions.CatalogManage)
            .WithSummary("Which services the city offers. A selected trade covers all its services. Professionals' services are never changed.");

        // Audit log
        admin.MapGet("/audit", (string? entityType, string? search, string? sort, string? dir, int? page, int? pageSize, PaginationPolicy paging,
                AdminQueries q, CancellationToken ct) =>
                q.GetAuditLogAsync(entityType, ListSorts.Audit.Query(search, sort, dir), paging.Request(page, pageSize), ct))
            .WithSummary("The audit log, newest first. search: action, entity, entity id, or the phone digits or name of who did it or whom it affected; "
                + "sort: occurredAt or action; dir: asc or desc.")
            .RequirePermission(Permissions.AuditView);

        return api;
    }

    private static EvidenceTypeInput ToInput(EvidenceTypeRequest b) =>
        new(b.Category, b.IsRequired, b.IsActive, b.SortOrder, b.NameEn, b.NameHi, b.HelpEn, b.HelpHi, b.HindiReviewed);

    private static CityInput ToInput(CityRequest b) => new(b.StateId, b.NameEn, b.NameHi, b.Latitude, b.Longitude, b.ServiceRadiusKm, b.HindiReviewed);

    private static CategoryInput ToInput(CategoryRequest b) => new(b.ParentId, b.Slug, b.Icon, b.SortOrder, b.IsActive, b.NameEn, b.NameHi, b.HindiReviewed);
}
