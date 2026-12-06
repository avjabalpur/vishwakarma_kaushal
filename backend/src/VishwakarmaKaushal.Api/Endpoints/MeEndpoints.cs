using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Users.GetMe;
using VishwakarmaKaushal.Application.Users.UpdateMe;
using static VishwakarmaKaushal.Api.Errors.EndpointResults;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>PreferredLocale is "en" or "hi".</summary>
public sealed record UpdateMeRequest(string? DisplayName, string? PreferredLocale);

internal static class MeEndpoints
{
    public static RouteGroupBuilder MapMeEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/me", GetMeAsync)
            .WithTags("Users")
            .RequireAuthorization()
            .WithSummary("The signed-in user: profile, roles and permissions.");

        api.MapPut("/me", async Task<Results<NoContent, ProblemHttpResult>> (UpdateMeRequest b, ICurrentUser currentUser, UpdateMeHandler handler,
                HttpContext http, CancellationToken ct) =>
                NoContentOr(await handler.HandleAsync(currentUser.RequireUserId(), b.DisplayName, b.PreferredLocale, ct), http))
            .WithTags("Users")
            .RequireAuthorization()
            .WithSummary("Account settings: display name and preferred language.");

        return api;
    }

    private static async Task<Results<Ok<MeResult>, ProblemHttpResult>> GetMeAsync(
        HttpContext http, ICurrentUser currentUser, GetMeHandler handler, CancellationToken ct)
    {
        var result = await handler.HandleAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);
    }
}
