using VishwakarmaKaushal.Application.Auth;

namespace VishwakarmaKaushal.Api.Auth;

/// <summary>Settings from "Auth:Cookies". The website receives its tokens only as httpOnly cookies.</summary>
public sealed class CookieSettings
{
    public const string SectionName = "Auth:Cookies";

    /// <summary>e.g. "vishwakarmakaushal.com" so both the site and api. subdomain receive them. Empty = current host only.</summary>
    public string Domain { get; init; } = string.Empty;

    /// <summary>Send only over HTTPS. Keep true everywhere except automated tests over plain HTTP.</summary>
    public bool Secure { get; init; } = true;

    public string AccessCookieName { get; init; } = "vk_at";

    public string RefreshCookieName { get; init; } = "vk_rt";
}

internal static class TokenCookies
{
    /// <summary>The web app sends this header on every request; it also forces a CORS preflight (CSRF protection).</summary>
    public const string ClientHeader = "X-VK-Client";

    public static bool IsWebClient(HttpRequest request) =>
        string.Equals(request.Headers[ClientHeader], "web", StringComparison.OrdinalIgnoreCase);

    public static void Write(HttpResponse response, CookieSettings settings, AuthSession session)
    {
        response.Cookies.Append(settings.AccessCookieName, session.AccessToken.Value, Options(settings, session.AccessToken.ExpiresAt));
        response.Cookies.Append(settings.RefreshCookieName, session.RefreshToken.Value, Options(settings, session.RefreshToken.ExpiresAt));
    }

    public static void Clear(HttpResponse response, CookieSettings settings)
    {
        response.Cookies.Delete(settings.AccessCookieName, Options(settings, expires: null));
        response.Cookies.Delete(settings.RefreshCookieName, Options(settings, expires: null));
    }

    private static CookieOptions Options(CookieSettings settings, DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        Secure = settings.Secure,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        Domain = string.IsNullOrWhiteSpace(settings.Domain) ? null : settings.Domain,
        Expires = expires,
        IsEssential = true,
    };
}
