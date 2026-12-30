import type { components } from "@/services/api/schema";

export type ProviderSearchResult = components["schemas"]["ProviderSearchResult"];
export type ProviderSearchItem = components["schemas"]["ProviderSearchItem"];
export type FeaturedProvider = components["schemas"]["FeaturedProvider"];

/** Whether more search results follow this page (the API decides the page size). */
export function hasMoreResults(result: ProviderSearchResult): boolean {
  return Number(result.page) * Number(result.pageSize) < Number(result.total);
}
