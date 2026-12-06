import "server-only";
import { cache } from "react";
import { getServerApi } from "@/services/api/server-client";
import type { ProviderDashboard } from "../types/dashboard";

/**
 * The signed-in provider's profile and work counts, or null when they have not started registration (or the API
 * refuses). Cached per request: the panel gate and the dashboard page both read it.
 */
export const getProviderDashboard = cache(async (): Promise<ProviderDashboard | null> => {
  const { data } = await (await getServerApi()).GET("/api/v1/me/provider/dashboard");
  return data ?? null;
});
