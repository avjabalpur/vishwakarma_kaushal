using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Api.Errors;

/// <summary>Maps an Application Result to a typed HTTP result (success or Problem Details).</summary>
internal static class EndpointResults
{
    public static Results<Ok<T>, ProblemHttpResult> Respond<T>(Result<T> result, HttpContext http) =>
        result.IsSuccess ? TypedResults.Ok(result.Value) : result.Error!.ToProblem(http);

    public static Results<NoContent, ProblemHttpResult> NoContentOr(Result result, HttpContext http) =>
        result.IsSuccess ? TypedResults.NoContent() : result.Error!.ToProblem(http);
}
