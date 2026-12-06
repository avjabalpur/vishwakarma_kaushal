import "server-only";
import { cacheLife, cacheTag } from "next/cache";
import { publicApi } from "@/services/api/public-client";
import { CATALOG_TAG, type CategoryItem, type RegionAudience, type RegionItem } from "../types/catalog";

/** Active trades and services. Same for every visitor, so cached (admins' changes show within minutes). */
export async function getCategories(): Promise<CategoryItem[]> {
  "use cache";
  cacheLife("minutes");
  cacheTag(CATALOG_TAG);
  const { data } = await publicApi.GET("/api/v1/categories");
  return data ?? [];
}

/**
 * Cities we operate in, with their states. "providers": open for registration (onboarding or live);
 * "customers": live only. An admin's change clears the "catalog" tag at once.
 */
export async function getRegions(audience: RegionAudience): Promise<RegionItem[]> {
  "use cache";
  cacheLife("hours");
  cacheTag(CATALOG_TAG);
  const { data } = await publicApi.GET("/api/v1/regions", { params: { query: { audience } } });
  return data ?? [];
}
