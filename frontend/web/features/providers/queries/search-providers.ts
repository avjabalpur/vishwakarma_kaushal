import "server-only";
import { connection } from "next/server";
import { publicApi } from "@/services/api/public-client";
import type { ListParams } from "@/lib/list-query";
import type { ProviderSearchResult } from "../types/provider-search";

/** Professionals for a service or trade in a city; null when the API is unavailable. Not cached: availability changes. */
export async function searchProviders(
  categoryId: string,
  regionId: string,
  list: ListParams,
  page: number,
): Promise<ProviderSearchResult | null> {
  // Request-time data: never part of a prerender.
  await connection();
  try {
    const { data } = await publicApi.GET("/api/v1/providers/search", {
      params: { query: { categoryId, regionId, ...list, page } },
      cache: "no-store",
    });
    return data ?? null;
  } catch {
    return null;
  }
}
