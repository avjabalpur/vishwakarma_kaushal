"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import { readListParams, type ListParams } from "@/lib/list-query";
import { toPageNumber } from "@/lib/paging";
import { ProviderResultItems } from "../components/provider-results";
import { searchProviders } from "../queries/search-providers";
import { hasMoreResults } from "../types/provider-search";

/** The next page of public search results, rendered. Anyone may call it: it reads only public data. Null on errors. */
export async function loadProviderResults(
  categoryId: string,
  regionId: string,
  list: ListParams,
  page: number,
): Promise<MorePage | null> {
  if (typeof categoryId !== "string" || typeof regionId !== "string") return null;
  // Anyone can call this action, so the search and sort are read again like URL values.
  const result = await searchProviders(categoryId, regionId, readListParams({ ...list }), toPageNumber(page));
  return result
    ? { items: <ProviderResultItems items={result.items} />, hasMore: hasMoreResults(result) }
    : null;
}
