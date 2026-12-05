using System.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Api.Errors;

/// <summary>Turns an expected <see cref="Error"/> into an RFC 9457 Problem Details response with a stable errorCode.</summary>
internal static class ProblemResults
{
    public static ProblemHttpResult ToProblem(this Error error, HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(error);
        ArgumentNullException.ThrowIfNull(context);

        var status = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.TooManyRequests => StatusCodes.Status429TooManyRequests,
            _ => StatusCodes.Status500InternalServerError,
        };

        return TypedResults.Problem(
            statusCode: status,
            detail: error.Message,
            type: $"https://vishwakarmakaushal.com/errors/{error.Code}",
            extensions: new Dictionary<string, object?>
            {
                ["errorCode"] = error.Code,
                ["traceId"] = Activity.Current?.Id ?? context.TraceIdentifier,
            });
    }
}
