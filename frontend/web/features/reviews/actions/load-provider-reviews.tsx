"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import { readListParams, type ListParams } from "@/lib/list-query";
import { hasNextPage, toPageNumber } from "@/lib/paging";
import { ProviderReviewItems } from "../components/provider-reviews";
import { getProviderReviews } from "../queries/get-reviews";

/** The next page of a professional's public reviews, rendered. Anyone may call it: it reads only public data. Null on errors. */
export async function loadProviderReviews(
  providerId: string,
  list: ListParams,
  page: number,
): Promise<MorePage | null> {
  if (typeof providerId !== "string") return null;
  // Anyone can call this action, so the sort is read again like URL values.
  const result = await getProviderReviews(providerId, readListParams({ ...list }), toPageNumber(page));
  return result
    ? { items: <ProviderReviewItems items={result.items} />, hasMore: hasNextPage(result) }
    : null;
}
