import "server-only";
import { cacheLife, cacheTag } from "next/cache";
import { publicApi } from "@/services/api/public-client";
import type { CategoryItem, RegionItem } from "../types/catalog";

/** Active trades and services. Same for every visitor, so cached (admins' changes show within minutes). */
export async function getCategories(): Promise<CategoryItem[]> {
  "use cache";
  cacheLife("minutes");
  cacheTag("catalog");
  const { data } = await publicApi.GET("/api/v1/categories");
  return data ?? [];
}

/** Active states and cities. */
export async function getRegions(): Promise<RegionItem[]> {
  "use cache";
  cacheLife("hours");
  cacheTag("catalog");
  const { data } = await publicApi.GET("/api/v1/regions");
  return data ?? [];
}
