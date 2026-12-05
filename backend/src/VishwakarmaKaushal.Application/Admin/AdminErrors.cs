using VishwakarmaKaushal.Domain.Common;

namespace VishwakarmaKaushal.Application.Admin;

public static class AdminErrors
{
    public static readonly Error UserNotFound = Error.NotFound("admin.user_not_found", "User not found.");

    public static readonly Error UnknownRole = Error.Validation("admin.unknown_role", "One or more roles do not exist.");

    public static readonly Error UnknownPermission = Error.Validation("admin.unknown_permission", "One or more permissions do not exist.");

    public static readonly Error CannotRemoveOwnAdmin =
        Error.Conflict("admin.cannot_remove_own_admin", "You cannot remove your own administrator role.");

    public static readonly Error CannotBlockSelf = Error.Conflict("admin.cannot_block_self", "You cannot block your own account.");

    public static readonly Error RoleNotFound = Error.NotFound("admin.role_not_found", "Role not found.");

    public static readonly Error RoleExists = Error.Conflict("admin.role_exists", "A role with this code already exists.");

    public static readonly Error InvalidRoleCode =
        Error.Validation("admin.invalid_role_code", "Use lowercase letters and underscores only, e.g. samaj_verifier.");

    public static readonly Error SystemRoleLocked =
        Error.Conflict("admin.system_role_locked", "System roles cannot be deleted, and the admin role's permissions cannot be reduced.");

    public static readonly Error RoleInUse = Error.Conflict("admin.role_in_use", "Remove this role from all users before deleting it.");

    public static readonly Error CategoryNotFound = Error.NotFound("admin.category_not_found", "Category not found.");

    public static readonly Error CategorySlugExists = Error.Conflict("admin.category_slug_exists", "A category with this slug already exists.");

    public static readonly Error InvalidCategory = Error.Validation(
        "admin.invalid_category",
        "Slug must use lowercase letters, digits and hyphens; English and Hindi names are required (max 120 characters).");

    public static readonly Error InvalidCategoryParent =
        Error.Validation("admin.invalid_category_parent", "Services can only be added under a top-level trade.");
}
