using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Admin;

/// <summary>Role assignment and blocking of user accounts.</summary>
public sealed class AdminUserCommands(
    IAdminWriteRepository repository,
    IUserRepository users,
    IRefreshTokenStore refreshTokens,
    IUserAccessCache accessCache,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    IClock clock)
{
    /// <summary>Replaces the user's roles. Takes effect on their next request (cached permissions are cleared).</summary>
    public async Task<Result> SetRolesAsync(Guid userId, IReadOnlyCollection<string>? roles, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var requested = (roles ?? []).Select(r => r.Trim()).Where(r => r.Length > 0).Distinct(StringComparer.Ordinal).ToArray();

        if (!await repository.UserExistsAsync(userId, ct).ConfigureAwait(false))
        {
            return AdminErrors.UserNotFound;
        }

        var existing = await repository.FindExistingRolesAsync(requested, ct).ConfigureAwait(false);
        if (existing.Count != requested.Length)
        {
            return AdminErrors.UnknownRole;
        }

        if (userId == adminId && !requested.Contains("admin", StringComparer.Ordinal))
        {
            return AdminErrors.CannotRemoveOwnAdmin;
        }

        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            await repository.SetUserRolesAsync(userId, requested, adminId, ct).ConfigureAwait(false);
            await audit.WriteAsync(new AuditEntry(adminId, "admin", "user.roles_changed", "user", userId, new { roles = requested }), ct)
                .ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }

        await accessCache.InvalidateAsync(userId, ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Blocks the account: all sessions end immediately (new security stamp, refresh tokens revoked).</summary>
    public async Task<Result> BlockAsync(Guid userId, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        if (userId == adminId)
        {
            return AdminErrors.CannotBlockSelf;
        }

        if (!await repository.UserExistsAsync(userId, ct).ConfigureAwait(false))
        {
            return AdminErrors.UserNotFound;
        }

        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            await repository.SetUserStatusAsync(userId, "blocked", ct).ConfigureAwait(false);
            await users.RotateSecurityStampAsync(userId, ct).ConfigureAwait(false);
            await refreshTokens.RevokeAllForUserAsync(userId, clock.UtcNow, ct).ConfigureAwait(false);
            await audit.WriteAsync(new AuditEntry(adminId, "admin", "user.blocked", "user", userId), ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }

        await accessCache.InvalidateAsync(userId, ct).ConfigureAwait(false);
        return Result.Success();
    }

    public async Task<Result> UnblockAsync(Guid userId, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        if (!await repository.UserExistsAsync(userId, ct).ConfigureAwait(false))
        {
            return AdminErrors.UserNotFound;
        }

        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            await repository.SetUserStatusAsync(userId, "active", ct).ConfigureAwait(false);
            await audit.WriteAsync(new AuditEntry(adminId, "admin", "user.unblocked", "user", userId), ct).ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }

        await accessCache.InvalidateAsync(userId, ct).ConfigureAwait(false);
        return Result.Success();
    }
}
