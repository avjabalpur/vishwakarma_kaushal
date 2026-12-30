import "server-only";
import { connection } from "next/server";
import { cache } from "react";
import { publicApi } from "@/services/api/public-client";
import { getServerApi } from "@/services/api/server-client";
import { readOrThrow } from "@/services/api/unavailable";
import type { PortfolioProject, PublicProviderProfile } from "../types/portfolio";

/** The signed-in professional's projects (hidden ones included); null when unavailable. */
export async function getOwnPortfolio(): Promise<PortfolioProject[] | null> {
  try {
    const { data } = await (await getServerApi()).GET("/api/v1/me/provider/portfolio");
    return data ?? null;
  } catch {
    return null;
  }
}

/** Admins: one professional's projects, hidden ones included; null when unavailable. */
export async function getAdminPortfolio(providerId: string): Promise<PortfolioProject[] | null> {
  try {
    const { data } = await (
      await getServerApi()
    ).GET("/api/v1/admin/providers/{id}/portfolio", {
      params: { path: { id: providerId } },
    });
    return data ?? null;
  } catch {
    return null;
  }
}

/**
 * An approved professional's public page (profile, services, published portfolio); null when not available. Read at
 * request time (once per request): the portfolio changes whenever the professional edits it. Throws when the API is
 * unavailable.
 */
export const getPublicProfile = cache(async (providerId: string): Promise<PublicProviderProfile | null> => {
  await connection();
  return readOrThrow(() =>
    publicApi.GET("/api/v1/providers/{id}/profile", { params: { path: { id: providerId } } }),
  );
});
