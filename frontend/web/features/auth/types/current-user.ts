/** The signed-in user as the web app needs it (from GET /api/v1/me). */
export type CurrentUser = {
  id: string;
  phone: string;
  displayName: string | null;
  /** "en" or "hi". */
  preferredLocale: string;
  roles: string[];
  permissions: string[];
};
