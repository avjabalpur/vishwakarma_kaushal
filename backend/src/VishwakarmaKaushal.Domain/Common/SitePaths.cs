namespace VishwakarmaKaushal.Domain.Common;

/// <summary>
/// Links that admins set (announcements, QR codes) may only point to pages of our own website, so they can never be
/// used to send people to another site.
/// </summary>
public static class SitePaths
{
    public const int MaxLength = 200;

    /// <summary>
    /// True for a path on our site such as "/" or "/services?category=carpentry". Rejects full URLs,
    /// protocol-relative "//host" and backslashes, whitespace and control characters.
    /// </summary>
    public static bool IsInternal(string? path) =>
        path is { Length: > 0 and <= MaxLength }
        && path[0] == '/'
        && !path.StartsWith("//", StringComparison.Ordinal)
        && !path.Any(c => c == '\\' || char.IsWhiteSpace(c) || char.IsControl(c));
}
