"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import { hasNextPage, toPageNumber } from "@/lib/paging";
import { AdminComplaintItems } from "../components/admin-complaint-list";
import { getAdminComplaints, type AdminComplaintFilters } from "../queries/get-complaints";

/** The next page of the admin complaint list, rendered; the API checks the admin's permission. Null on errors. */
export async function loadAdminComplaints(
  filters: AdminComplaintFilters,
  page: number,
): Promise<MorePage | null> {
  const result = await getAdminComplaints({ ...filters, page: toPageNumber(page) }).catch(() => null);
  return result
    ? { items: <AdminComplaintItems items={result.items} />, hasMore: hasNextPage(result) }
    : null;
}
