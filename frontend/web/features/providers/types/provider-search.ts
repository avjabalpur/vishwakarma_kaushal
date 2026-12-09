import type { components } from "@/services/api/schema";

export type ProviderSearchResult = components["schemas"]["ProviderSearchResult"];
export type ProviderSearchItem = components["schemas"]["ProviderSearchItem"];

/** Results per page (same as the API). */
export const PROVIDER_SEARCH_PAGE_SIZE = 20;
