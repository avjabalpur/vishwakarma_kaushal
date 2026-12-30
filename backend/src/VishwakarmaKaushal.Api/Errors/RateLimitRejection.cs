using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Api.Errors;

/// <summary>
/// A request refused by a rate limit gets the same Problem Details as other errors (errorCode "rate_limited"), so apps
/// can show a translated message, plus Retry-After in seconds when the limiter knows it.
/// </summary>
internal static class RateLimitRejection
{
    public static readonly Error RateLimited = Error.TooManyRequests(
        "rate_limited", "Too many attempts. Please wait a minute and try again.");

    public static async ValueTask WriteAsync(OnRejectedContext context, CancellationToken ct)
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        }

        await RateLimited.ToProblem(context.HttpContext).ExecuteAsync(context.HttpContext).ConfigureAwait(false);
    }
}
