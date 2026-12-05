using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Common.Abstractions;

namespace VishwakarmaKaushal.Application.Auth.Logout;

public sealed record LogoutCommand(Guid? SessionFamilyId, string? RefreshToken);

/// <summary>Ends the current login on this device. Always succeeds, so logout never fails for the user.</summary>
public sealed class LogoutHandler(IRefreshTokenStore refreshTokens, IClock clock)
{
    public async Task HandleAsync(LogoutCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var now = clock.UtcNow;

        if (command.SessionFamilyId is { } family)
        {
            await refreshTokens.RevokeFamilyAsync(family, now, cancellationToken).ConfigureAwait(false);
        }
        else if (!string.IsNullOrWhiteSpace(command.RefreshToken))
        {
            await refreshTokens.RevokeFamilyOfTokenAsync(command.RefreshToken, now, cancellationToken).ConfigureAwait(false);
        }
    }
}

/// <summary>Ends every login of the user on every device, effective immediately (new security stamp).</summary>
public sealed class LogoutEverywhereHandler(
    IRefreshTokenStore refreshTokens,
    IUserRepository users,
    IUserAccessCache accessCache,
    IUnitOfWork unitOfWork,
    IClock clock)
{
    public async Task HandleAsync(Guid userId, CancellationToken cancellationToken)
    {
        await using (var transaction = await unitOfWork.BeginAsync(cancellationToken).ConfigureAwait(false))
        {
            await refreshTokens.RevokeAllForUserAsync(userId, clock.UtcNow, cancellationToken).ConfigureAwait(false);
            await users.RotateSecurityStampAsync(userId, cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        }

        await accessCache.InvalidateAsync(userId, cancellationToken).ConfigureAwait(false);
    }
}
