using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Users.UpdateMe;

/// <summary>Account settings the user can change themselves: the name shown to others and the preferred language.</summary>
public sealed class UpdateMeHandler(IUserRepository users)
{
    private static readonly string[] SupportedLocales = ["en", "hi"];

    public static readonly Error InvalidSettings =
        Error.Validation("user.invalid_settings", "Enter a name of 2 to 100 characters and choose English or Hindi.");

    public async Task<Result> HandleAsync(Guid userId, string? displayName, string? preferredLocale, CancellationToken cancellationToken)
    {
        var name = displayName?.Trim() ?? string.Empty;
        var locale = preferredLocale?.Trim() ?? string.Empty;
        if (name.Length is < 2 or > 100 || !SupportedLocales.Contains(locale))
        {
            return InvalidSettings;
        }

        await users.UpdateSettingsAsync(userId, name, locale, cancellationToken).ConfigureAwait(false);
        return Result.Success();
    }
}
