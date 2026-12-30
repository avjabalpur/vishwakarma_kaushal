using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Auth;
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
        var requested = (roles ?? []).Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => r.Trim()).Distinct(StringComparer.Ordinal).ToArray();

        if (!await repository.UserExistsAsync(userId, ct).ConfigureAwait(false))
        {
            return AdminErrors.UserNotFound;
        }

        var existing = await repository.FindExistingRolesAsync(requested, ct).ConfigureAwait(false);
        if (existing.Count != requested.Length)
        {
            return AdminErrors.UnknownRole;
        }

        if (userId == adminId && !requested.Contains(Roles.SuperAdmin, StringComparer.Ordinal))
        {
            return AdminErrors.CannotRemoveOwnSuperAdmin;
        }

        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            if (!requested.Contains(Roles.SuperAdmin, StringComparer.Ordinal)
                && await IsLastSuperAdminAsync(userId, ct).ConfigureAwait(false))
            {
                return AdminErrors.LastSuperAdmin;
            }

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

        if (!await MayChangeStatusAsync(adminId, userId, ct).ConfigureAwait(false))
        {
            return AdminErrors.SuperAdminOnly;
        }

        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            if (await IsLastSuperAdminAsync(userId, ct).ConfigureAwait(false))
            {
                return AdminErrors.LastSuperAdmin;
            }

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

        if (!await MayChangeStatusAsync(adminId, userId, ct).ConfigureAwait(false))
        {
            return AdminErrors.SuperAdminOnly;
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

    /// <summary>Customers and professionals: anyone who may block users. Admins of any kind: only those who manage roles.</summary>
    private async Task<bool> MayChangeStatusAsync(Guid adminId, Guid userId, CancellationToken ct)
    {
        var target = await users.GetAccessAsync(userId, ct).ConfigureAwait(false);
        if (target is null || !Permissions.IsAdministrative(target.Permissions))
        {
            return true;
        }

        var admin = await users.GetAccessAsync(adminId, ct).ConfigureAwait(false);
        return admin is not null && admin.Permissions.Contains(Permissions.UsersRolesManage, StringComparer.Ordinal);
    }

    private async Task<bool> IsLastSuperAdminAsync(Guid userId, CancellationToken ct)
    {
        // The lock comes first, so the roles read next include what a concurrent removal just committed.
        var otherExists = await repository.LockOtherSuperAdminExistsAsync(userId, ct).ConfigureAwait(false);
        var access = await users.GetAccessAsync(userId, ct).ConfigureAwait(false);
        return !otherExists && access is not null && access.Roles.Contains(Roles.SuperAdmin, StringComparer.Ordinal);
    }
}
