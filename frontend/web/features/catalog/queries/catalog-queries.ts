import "server-only";
import { cacheLife, cacheTag } from "next/cache";
import { publicApi } from "@/services/api/public-client";
import { CATALOG_TAG, type CategoryItem, type RegionAudience, type RegionItem } from "../types/catalog";

/**
 * Active trades and services. With a city: only the services offered there (and their trades); nothing when the city
 * is not open to the audience. Cached per city (admins' changes clear the "catalog" tag at once).
 */
export async function getCategories(city?: {
  regionId: string;
  audience: RegionAudience;
}): Promise<CategoryItem[]> {
  "use cache";
  cacheLife("minutes");
  cacheTag(CATALOG_TAG);
  const { data } = await publicApi.GET("/api/v1/categories", {
    params: { query: city ? { regionId: city.regionId, audience: city.audience } : {} },
  });
  // An error is never cached: an empty list would say "not in your city" long after the API is back.
  if (!data) throw new Error("The catalog could not be read from the API");
  return data;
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
  // An error is never cached: an empty list would say "not in your city" long after the API is back.
  if (!data) throw new Error("The catalog could not be read from the API");
  return data;
}
