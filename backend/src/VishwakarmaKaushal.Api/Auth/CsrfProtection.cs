using Microsoft.Extensions.Options;

namespace VishwakarmaKaushal.Api.Auth;

/// <summary>
/// Cookies are sent by the browser automatically, so a state-changing request that is authenticated by cookie must
/// also carry "X-VK-Client: web". Other sites cannot add that header without a CORS preflight, which only our web
/// origins pass. Requests using an Authorization header (mobile) are not affected.
/// </summary>
internal static class CsrfProtection
{
    public static IApplicationBuilder UseCookieCsrfProtection(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var request = context.Request;
            var settings = context.RequestServices.GetRequiredService<IOptions<CookieSettings>>().Value;
            var unsafeMethod = !(HttpMethods.IsGet(request.Method) || HttpMethods.IsHead(request.Method) || HttpMethods.IsOptions(request.Method));
            var usesCookies = request.Cookies.ContainsKey(settings.AccessCookieName) || request.Cookies.ContainsKey(settings.RefreshCookieName);

            if (unsafeMethod && usesCookies && !request.Headers.ContainsKey("Authorization") && !TokenCookies.IsWebClient(request))
            {
                await TypedResults.Problem(
                        statusCode: StatusCodes.Status403Forbidden,
                        detail: "Missing X-VK-Client header.",
                        type: "https://vishwakarmakaushal.com/errors/auth.csrf_header_missing",
                        extensions: new Dictionary<string, object?> { ["errorCode"] = "auth.csrf_header_missing" })
                    .ExecuteAsync(context)
                    .ConfigureAwait(false);
                return;
            }

            await next(context).ConfigureAwait(false);
        });
}
