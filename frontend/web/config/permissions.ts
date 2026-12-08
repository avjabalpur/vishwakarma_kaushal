/** Permissions that make someone an administrator of some kind (any one of them opens the admin panel). */
export const ADMIN_PERMISSIONS = [
  "verification.review",
  "verification.documents.view",
  "provider.suspend",
  "catalog.manage",
  "marketplace.review.moderate",
  "marketplace.complaint.manage",
  "users.view",
  "users.roles.manage",
  "users.status.manage",
  "audit.view",
  "settings.view",
  "settings.manage",
  "providers.manage",
  "verification.types.manage",
  "announcements.manage",
  "promotions.manage",
  "referrals.manage",
] as const;

export function hasAdminAccess(permissions: readonly string[]): boolean {
  return permissions.some((permission) => (ADMIN_PERMISSIONS as readonly string[]).includes(permission));
}

/** Holds the provider role (onboarding started); approval is checked separately by the API. */
export function isProvider(roles: readonly string[]): boolean {
  return roles.includes("provider");
}
