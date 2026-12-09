using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Users.GetMe;

public sealed record MeResult(
    Guid Id,
    string Phone,
    string? DisplayName,
    string PreferredLocale,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    Guid? HomeRegionId,
    bool NeedsOnboarding);

/// <summary>The signed-in user's profile, roles and permissions (used by the apps to show the right screens).</summary>
public sealed class GetMeHandler(IUserRepository users, IUserAccessCache accessCache)
{
    private static readonly Error NotFound = Error.NotFound("user.not_found", "User not found.");

    public async Task<Result<MeResult>> HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(userId, cancellationToken).ConfigureAwait(false);
        var access = await accessCache.GetAsync(userId, cancellationToken).ConfigureAwait(false);
        if (user is null || access is null)
        {
            return NotFound;
        }

        return new MeResult(user.Id, user.PhoneE164, user.DisplayName, user.PreferredLocale, access.Roles, access.Permissions,
            user.HomeRegionId, !user.IsOnboarded);
    }
}
