using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.Extensions.Options;
using VishwakarmaKaushal.Api.Auth;
using VishwakarmaKaushal.Api.Errors;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Auth.Logout;
using VishwakarmaKaushal.Application.Auth.RefreshSession;
using VishwakarmaKaushal.Application.Auth.RequestOtp;
using VishwakarmaKaushal.Application.Auth.VerifyOtp;
using VishwakarmaKaushal.Application.Common.Abstractions;

namespace VishwakarmaKaushal.Api.Endpoints;

/// <summary>ReferralCode: optional; an unknown code is refused, so it can be corrected before the account exists.</summary>
public sealed record RequestOtpRequest(string? Phone, string? ReferralCode = null);

public sealed record OtpRequestedResponse(int ExpiresInSeconds, int ResendAfterSeconds);

/// <summary>ReferralCode: optional code of the person who invited a new user; ignored for existing accounts and when unknown.</summary>
public sealed record VerifyOtpRequest(string? Phone, string? Code, string? ReferralCode = null);

/// <summary>Mobile clients send the refresh token in the body; the website sends it as a cookie.</summary>
public sealed record RefreshTokenRequest(string? RefreshToken);

/// <summary>
/// Login result. The website gets only the expiry (tokens are in httpOnly cookies);
/// the mobile app also gets the tokens.
/// </summary>
public sealed record LoginResponse(
    Guid UserId,
    bool IsNewUser,
    DateTimeOffset AccessTokenExpiresAt,
    string? AccessToken = null,
    string? RefreshToken = null,
    DateTimeOffset? RefreshTokenExpiresAt = null);

internal static class AuthEndpoints
{
    public const string OtpRateLimitPolicy = "otp";

    public static RouteGroupBuilder MapAuthEndpoints(this RouteGroupBuilder api)
    {
        var auth = api.MapGroup("/auth").WithTags("Auth").AllowAnonymous();

        auth.MapPost("/otp/request", RequestOtpAsync)
            .RequireRateLimiting(OtpRateLimitPolicy)
            .WithSummary("Send a login code to a mobile number (currently always 010101; nothing is sent).");

        auth.MapPost("/otp/verify", VerifyOtpAsync)
            .RequireRateLimiting(OtpRateLimitPolicy)
            .WithSummary("Check the code and sign in. Creates the account on first login.");

        auth.MapPost("/refresh", RefreshAsync)
            .WithSummary("Exchange a refresh token for a new access + refresh token pair.");

        auth.MapPost("/logout", LogoutAsync)
            .WithSummary("Sign out on this device.");

        api.MapPost("/auth/logout-all", LogoutEverywhereAsync)
            .WithTags("Auth")
            .RequireAuthorization()
            .WithSummary("Sign out on every device, immediately.");

        return api;
    }

    private static async Task<Results<Accepted<OtpRequestedResponse>, ProblemHttpResult>> RequestOtpAsync(
        RequestOtpRequest body, HttpContext http, RequestOtpHandler handler, CancellationToken ct)
    {
        var result = await handler.HandleAsync(
            new RequestOtpCommand(body?.Phone, http.Connection.RemoteIpAddress?.ToString(), body?.ReferralCode), ct).ConfigureAwait(false);

        return result.IsSuccess
            ? TypedResults.Accepted((string?)null, new OtpRequestedResponse(result.Value.ExpiresInSeconds, result.Value.ResendAfterSeconds))
            : result.Error!.ToProblem(http);
    }

    private static async Task<Results<Ok<LoginResponse>, ProblemHttpResult>> VerifyOtpAsync(
        VerifyOtpRequest body, HttpContext http, VerifyOtpHandler handler, IOptions<CookieSettings> cookies, CancellationToken ct)
    {
        var isWeb = TokenCookies.IsWebClient(http.Request);
        var result = await handler.HandleAsync(
            new VerifyOtpCommand(body?.Phone, body?.Code, isWeb ? ClientType.Web : ClientType.Mobile, UserAgent(http), body?.ReferralCode), ct)
            .ConfigureAwait(false);

        return result.IsSuccess
            ? TypedResults.Ok(Respond(http, cookies.Value, result.Value, isWeb))
            : result.Error!.ToProblem(http);
    }

    private static async Task<Results<Ok<LoginResponse>, ProblemHttpResult>> RefreshAsync(
        RefreshTokenRequest? body, HttpContext http, RefreshSessionHandler handler, IOptions<CookieSettings> cookies, CancellationToken ct)
    {
        var isWeb = TokenCookies.IsWebClient(http.Request);
        var token = isWeb ? http.Request.Cookies[cookies.Value.RefreshCookieName] : body?.RefreshToken;

        var result = await handler.HandleAsync(new RefreshSessionCommand(token, UserAgent(http)), ct).ConfigureAwait(false);
        if (result.IsFailure)
        {
            if (isWeb)
            {
                TokenCookies.Clear(http.Response, cookies.Value);
            }

            return result.Error!.ToProblem(http);
        }

        return TypedResults.Ok(Respond(http, cookies.Value, result.Value, isWeb));
    }

    private static async Task<NoContent> LogoutAsync(
        RefreshTokenRequest? body, HttpContext http, ICurrentUser currentUser, LogoutHandler handler,
        IOptions<CookieSettings> cookies, CancellationToken ct)
    {
        var refreshToken = body?.RefreshToken ?? http.Request.Cookies[cookies.Value.RefreshCookieName];
        await handler.HandleAsync(new LogoutCommand(currentUser.SessionFamilyId, refreshToken), ct).ConfigureAwait(false);
        TokenCookies.Clear(http.Response, cookies.Value);
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> LogoutEverywhereAsync(
        HttpContext http, ICurrentUser currentUser, LogoutEverywhereHandler handler, IOptions<CookieSettings> cookies, CancellationToken ct)
    {
        await handler.HandleAsync(currentUser.RequireUserId(), ct).ConfigureAwait(false);
        TokenCookies.Clear(http.Response, cookies.Value);
        return TypedResults.NoContent();
    }

    private static LoginResponse Respond(HttpContext http, CookieSettings cookies, AuthSession session, bool isWeb)
    {
        if (isWeb)
        {
            TokenCookies.Write(http.Response, cookies, session);
            return new LoginResponse(session.UserId, session.IsNewUser, session.AccessToken.ExpiresAt);
        }

        return new LoginResponse(session.UserId, session.IsNewUser, session.AccessToken.ExpiresAt,
            session.AccessToken.Value, session.RefreshToken.Value, session.RefreshToken.ExpiresAt);
    }

    private static string? UserAgent(HttpContext http) => http.Request.Headers.UserAgent.ToString() is { Length: > 0 } ua ? ua : null;
}
