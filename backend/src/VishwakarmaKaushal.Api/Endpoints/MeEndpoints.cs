using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Application.Users.GetMe;

namespace VishwakarmaKaushal.Api.Endpoints;

internal static class MeEndpoints
{
    public static RouteGroupBuilder MapMeEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/me", GetMeAsync)
            .WithTags("Users")
            .RequireAuthorization()
            .WithSummary("The signed-in user: profile, roles and permissions.");

        return api;
    }

    private static async Task<Results<Ok<MeResult>, ProblemHttpResult>> GetMeAsync(
        HttpContext http, ICurrentUser currentUser, GetMeHandler handler, CancellationToken ct)
    {
        var result = await handler.HandleAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        return result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);
    }
}
