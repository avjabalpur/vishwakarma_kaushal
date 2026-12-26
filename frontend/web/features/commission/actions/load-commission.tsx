"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import type { ListParams } from "@/lib/list-query";
import { hasNextPage, toPageNumber } from "@/lib/paging";
import { BalanceItems } from "../components/admin-commission-list";
import { LedgerItems } from "../components/ledger-items";
import {
  getAdminLedger,
  getCommissionBalances,
  getMyLedger,
  type BalanceFilters,
} from "../queries/get-commission";

/** The next page of the signed-in professional's ledger, rendered. Null on errors. */
export async function loadMyLedger(list: ListParams, page: number): Promise<MorePage | null> {
  const result = await getMyLedger(list, toPageNumber(page));
  return result ? { items: <LedgerItems items={result.items} />, hasMore: hasNextPage(result) } : null;
}

/** The next page of a professional's ledger for admins; the API checks the permission. Null on errors. */
export async function loadAdminLedger(
  providerId: string,
  canManage: boolean,
  list: ListParams,
  page: number,
): Promise<MorePage | null> {
  const result = await getAdminLedger(providerId, list, toPageNumber(page));
  return result
    ? {
        items: <LedgerItems items={result.items} admin={{ providerId, canManage }} />,
        hasMore: hasNextPage(result),
      }
    : null;
}

/** The next page of the admin balance list. Null on errors. */
export async function loadCommissionBalances(
  filters: BalanceFilters,
  page: number,
): Promise<MorePage | null> {
  const result = await getCommissionBalances(filters, toPageNumber(page));
  return result ? { items: <BalanceItems items={result.items} />, hasMore: hasNextPage(result) } : null;
}
