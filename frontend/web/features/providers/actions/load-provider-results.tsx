"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import { toPageNumber } from "@/lib/paging";
import { ProviderResultItems } from "../components/provider-results";
import { searchProviders } from "../queries/search-providers";
import { hasMoreResults } from "../types/provider-search";

/** The next page of public search results, rendered. Anyone may call it: it reads only public data. Null on errors. */
export async function loadProviderResults(
  categoryId: string,
  regionId: string,
  page: number,
): Promise<MorePage | null> {
  if (typeof categoryId !== "string" || typeof regionId !== "string") return null;
  const result = await searchProviders(categoryId, regionId, toPageNumber(page));
  return result
    ? { items: <ProviderResultItems items={result.items} />, hasMore: hasMoreResults(result) }
    : null;
}
