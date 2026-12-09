import "server-only";
import { publicApi } from "@/services/api/public-client";
import type { ProviderSearchResult } from "../types/provider-search";

/** Professionals for a service or trade in a city; null when the API is unavailable. Not cached: availability changes. */
export async function searchProviders(
  categoryId: string,
  regionId: string,
  page: number,
): Promise<ProviderSearchResult | null> {
  try {
    const { data } = await publicApi.GET("/api/v1/providers/search", {
      params: { query: { categoryId, regionId, page } },
      cache: "no-store",
    });
    return data ?? null;
  } catch {
    return null;
  }
}
