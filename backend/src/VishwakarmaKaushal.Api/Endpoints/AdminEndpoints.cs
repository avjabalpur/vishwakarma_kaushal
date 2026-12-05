using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Admin;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Common;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Api.Endpoints;

public sealed record SetUserRolesRequest(IReadOnlyList<string>? Roles);

public sealed record CreateRoleRequest(string? Code, string? Name, string? Description = null, IReadOnlyList<string>? Permissions = null);

public sealed record SetRolePermissionsRequest(IReadOnlyList<string>? Permissions);

/// <summary>Create: Slug, NameEn and NameHi are required. Update: send only the fields to change.</summary>
public sealed record CategoryRequest(
    Guid? ParentId = null, string? Slug = null, string? Icon = null, int? SortOrder = null, bool? IsActive = null, string? NameEn = null, string? NameHi = null);

public sealed record CreatedIdResponse(Guid Id);

/// <summary>Admin panel API. Every endpoint requires a specific permission; every change is audited.</summary>
internal static class AdminEndpoints
{
    public static RouteGroupBuilder MapAdminEndpoints(this RouteGroupBuilder api)
    {
        var admin = api.MapGroup("/admin").WithTags("Admin");

        admin.MapGet("/stats", (AdminQueries q, CancellationToken ct) => q.GetStatsAsync(ct))
            .RequirePermission(Permissions.UsersView);

        // Users
        admin.MapGet("/users", (string? search, string? role, string? status, int? page, int? pageSize, AdminQueries q, CancellationToken ct) =>
                q.GetUsersAsync(search, role, status, new PageRequest(page, pageSize), ct))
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

        // Audit log
        admin.MapGet("/audit", (string? entityType, int? page, int? pageSize, AdminQueries q, CancellationToken ct) =>
                q.GetAuditLogAsync(entityType, new PageRequest(page, pageSize), ct))
            .RequirePermission(Permissions.AuditView);

        return api;
    }

    private static CategoryInput ToInput(CategoryRequest b) => new(b.ParentId, b.Slug, b.Icon, b.SortOrder, b.IsActive, b.NameEn, b.NameHi);

    private static Results<Ok<T>, ProblemHttpResult> Respond<T>(Result<T> result, HttpContext http) =>
        result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);

    private static Results<NoContent, ProblemHttpResult> NoContentOr(Result result, HttpContext http) =>
        result.IsSuccess ? TypedResults.NoContent() : result.Error!.ToProblem(http);
}
