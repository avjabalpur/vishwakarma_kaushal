using System.Text.RegularExpressions;
using VishwakarmaKaushal.Application.Admin.Abstractions;
using VishwakarmaKaushal.Application.Auth;
using VishwakarmaKaushal.Application.Auth.Abstractions;
using VishwakarmaKaushal.Application.Common.Abstractions;
using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Admin;

/// <summary>Roles are data: admins can add roles (e.g. a samaj verifier) and choose their permissions.</summary>
public sealed partial class AdminRoleCommands(
    IAdminWriteRepository repository,
    IUserAccessCache accessCache,
    IAuditLog audit,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser)
{
    public async Task<Result> CreateAsync(string? code, string? name, string? description, IReadOnlyCollection<string>? permissions, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var roleCode = code?.Trim() ?? string.Empty;
        var roleName = name?.Trim() ?? string.Empty;
        if (!RoleCode().IsMatch(roleCode) || roleCode.Length > 60)
        {
            return AdminErrors.InvalidRoleCode;
        }

        if (roleName.Length is 0 or > 60 || description?.Trim().Length > 500)
        {
            return AdminErrors.InvalidRoleText;
        }

        if (await repository.GetRoleAsync(roleCode, ct).ConfigureAwait(false) is not null)
        {
            return AdminErrors.RoleExists;
        }

        var permissionCodes = Normalize(permissions);
        if (!await AllPermissionsExistAsync(permissionCodes, ct).ConfigureAwait(false))
        {
            return AdminErrors.UnknownPermission;
        }

        if (permissionCodes.Intersect(Permissions.Reserved, StringComparer.Ordinal).Any())
        {
            return AdminErrors.ReservedPermission;
        }

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.CreateRoleAsync(roleCode, roleName, string.IsNullOrWhiteSpace(description) ? null : description.Trim(), ct).ConfigureAwait(false);
        await repository.SetRolePermissionsAsync(roleCode, permissionCodes, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "role.created", "role", Guid.Empty, new { code = roleCode, permissions = permissionCodes }), ct)
            .ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    /// <summary>Replaces a role's permissions. Users holding the role get the change on their next request.</summary>
    public async Task<Result> SetPermissionsAsync(string code, IReadOnlyCollection<string>? permissions, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var role = await repository.GetRoleAsync(code, ct).ConfigureAwait(false);
        if (role is null)
        {
            return AdminErrors.RoleNotFound;
        }

        if (role.Code == Roles.SuperAdmin)
        {
            return AdminErrors.SuperAdminRoleLocked;
        }

        var permissionCodes = Normalize(permissions);
        if (!await AllPermissionsExistAsync(permissionCodes, ct).ConfigureAwait(false))
        {
            return AdminErrors.UnknownPermission;
        }

        if (permissionCodes.Intersect(Permissions.Reserved, StringComparer.Ordinal).Any())
        {
            return AdminErrors.ReservedPermission;
        }

        // The admin role can gain permissions but never lose them: give someone a narrower role instead.
        if (role.Code == "admin" && role.Permissions.Except(permissionCodes, StringComparer.Ordinal).Any())
        {
            return AdminErrors.SystemRoleLocked;
        }

        await using (var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false))
        {
            await repository.SetRolePermissionsAsync(code, permissionCodes, ct).ConfigureAwait(false);
            await audit.WriteAsync(new AuditEntry(adminId, "admin", "role.permissions_changed", "role", Guid.Empty, new { code, permissions = permissionCodes }), ct)
                .ConfigureAwait(false);
            await transaction.CommitAsync(ct).ConfigureAwait(false);
        }

        foreach (var userId in await repository.GetUserIdsWithRoleAsync(code, ct).ConfigureAwait(false))
        {
            await accessCache.InvalidateAsync(userId, ct).ConfigureAwait(false);
        }

        return Result.Success();
    }

    public async Task<Result> DeleteAsync(string code, CancellationToken ct)
    {
        var adminId = currentUser.RequireUserId();
        var role = await repository.GetRoleAsync(code, ct).ConfigureAwait(false);
        if (role is null)
        {
            return AdminErrors.RoleNotFound;
        }

        if (role.IsSystem)
        {
            return AdminErrors.SystemRoleLocked;
        }

        if (role.UserCount > 0)
        {
            return AdminErrors.RoleInUse;
        }

        await using var transaction = await unitOfWork.BeginAsync(ct).ConfigureAwait(false);
        await repository.DeleteRoleAsync(code, ct).ConfigureAwait(false);
        await audit.WriteAsync(new AuditEntry(adminId, "admin", "role.deleted", "role", Guid.Empty, new { code }), ct).ConfigureAwait(false);
        await transaction.CommitAsync(ct).ConfigureAwait(false);
        return Result.Success();
    }

    private async Task<bool> AllPermissionsExistAsync(string[] codes, CancellationToken ct) =>
        (await repository.FindExistingPermissionsAsync(codes, ct).ConfigureAwait(false)).Count == codes.Length;

    private static string[] Normalize(IReadOnlyCollection<string>? values) =>
        (values ?? []).Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v.Trim()).Distinct(StringComparer.Ordinal).ToArray();

    [GeneratedRegex("^[a-z]+(_[a-z]+)*$")]
    private static partial Regex RoleCode();
}
