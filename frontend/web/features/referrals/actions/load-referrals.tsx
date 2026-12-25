"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import { hasNextPage, toPageNumber } from "@/lib/paging";
import { ReferralItems } from "../components/referrals-list";
import { getReferrals, type ReferralFilters } from "../queries/referral-queries";

/** The next page of the admin referral list, rendered; the API checks the admin's permission. Null on errors. */
export async function loadReferrals(filters: ReferralFilters, page: number): Promise<MorePage | null> {
  const result = await getReferrals({ ...filters, page: toPageNumber(page) }).catch(() => null);
  return result ? { items: <ReferralItems items={result.items} />, hasMore: hasNextPage(result) } : null;
}
