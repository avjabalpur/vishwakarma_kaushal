export { ADMIN_PERMISSIONS, hasAdminAccess, SUPER_ADMIN_ROLE } from "@/config/permissions";

/** "users.roles.manage" → "users_roles_manage" (translation keys cannot contain dots). */
export function permissionKey(code: string): string {
  return code.replaceAll(".", "_");
}
