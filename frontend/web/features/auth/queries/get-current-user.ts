import "server-only";
import { cookies, headers } from "next/headers";
import { cache } from "react";
import { serverEnv } from "@/config/server-env";
import { getServerApi } from "@/services/api/server-client";
import { ApiUnavailableError, readOrThrow } from "@/services/api/unavailable";
import { SESSION_UNAVAILABLE_HEADER } from "../config/routes";
import type { CurrentUser } from "../types/current-user";

/**
 * The signed-in user; null when signed out. Throws ApiUnavailableError when the API cannot tell, so a signed-in person
 * is not sent to the sign-in page while it is down: use this where a page needs the user.
 * Reads cookies, so callers must render inside <Suspense> (Cache Components). Wrapped in React cache(): the header,
 * layout and page share one API call per request. The API remains the security boundary.
 */
export const requireSession = cache(async (): Promise<CurrentUser | null> => {
  const [store, requestHeaders] = await Promise.all([cookies(), headers()]);
  if (!store.has(serverEnv.ACCESS_COOKIE_NAME)) {
    // The proxy could not renew the session because the API did not answer.
    if (requestHeaders.has(SESSION_UNAVAILABLE_HEADER)) throw new ApiUnavailableError();
    return null;
  }

  const api = await getServerApi();
  const data = await readOrThrow(() => api.GET("/api/v1/me"));
  return (
    data && {
      id: data.id,
      phone: data.phone,
      displayName: data.displayName,
      preferredLocale: data.preferredLocale,
      roles: data.roles,
      permissions: data.permissions,
      homeRegionId: data.homeRegionId ?? null,
      needsOnboarding: data.needsOnboarding,
    }
  );
});

/** The signed-in user, or null (also while the API is down): for the header and other parts that can do without. */
export async function getCurrentUser(): Promise<CurrentUser | null> {
  try {
    return await requireSession();
  } catch (error) {
    if (error instanceof ApiUnavailableError) return null;
    throw error;
  }
}
