import "server-only";
import { cookies } from "next/headers";
import { cache } from "react";
import { serverEnv } from "@/config/server-env";
import { getServerApi } from "@/services/api/server-client";
import type { CurrentUser } from "../types/current-user";

/**
 * The signed-in user, or null. Reads cookies, so callers must render inside <Suspense> (Cache Components).
 * Wrapped in React cache(): the header, layout and page share one API call per request.
 * The API remains the security boundary; this is only for showing the right UI.
 */
export const getCurrentUser = cache(async (): Promise<CurrentUser | null> => {
  const store = await cookies();
  if (!store.has(serverEnv.ACCESS_COOKIE_NAME)) {
    return null;
  }

  try {
    const api = await getServerApi();
    const { data } = await api.GET("/api/v1/me");
    if (!data) {
      return null;
    }

    return {
      id: data.id,
      phone: data.phone,
      displayName: data.displayName,
      preferredLocale: data.preferredLocale,
      roles: data.roles,
      permissions: data.permissions,
      homeRegionId: data.homeRegionId ?? null,
      needsOnboarding: data.needsOnboarding,
    };
  } catch {
    // API unreachable: show the signed-out state rather than breaking the page.
    return null;
  }
});
