"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import { hasNextPage, toPageNumber } from "@/lib/paging";
import { AdminReviewItems } from "../components/admin-reviews-list";
import { getAdminReviews, type AdminReviewFilters } from "../queries/get-reviews";

/** The next page of the admin review list, rendered; the API checks the admin's permission. Null on errors. */
export async function loadAdminReviews(filters: AdminReviewFilters, page: number): Promise<MorePage | null> {
  const result = await getAdminReviews({ ...filters, page: toPageNumber(page) }).catch(() => null);
  return result ? { items: <AdminReviewItems items={result.items} />, hasMore: hasNextPage(result) } : null;
}
