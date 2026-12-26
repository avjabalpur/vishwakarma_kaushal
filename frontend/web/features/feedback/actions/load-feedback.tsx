"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import type { ListParams } from "@/lib/list-query";
import { hasNextPage, toPageNumber } from "@/lib/paging";
import { AdminFeedbackItems } from "../components/admin-feedback-list";
import { MyFeedbackItems } from "../components/feedback-centre";
import { getAdminFeedback, getMyFeedback, type AdminFeedbackFilters } from "../queries/get-feedback";

/** The next page of the admin feedback list, rendered; the API checks the admin's permission. Null on errors. */
export async function loadAdminFeedback(
  filters: AdminFeedbackFilters,
  page: number,
): Promise<MorePage | null> {
  const result = await getAdminFeedback({ ...filters, page: toPageNumber(page) }).catch(() => null);
  return result ? { items: <AdminFeedbackItems items={result.items} />, hasMore: hasNextPage(result) } : null;
}

/** The next page of the signed-in person's own feedback, rendered. Null on errors. */
export async function loadMyFeedback(list: ListParams, page: number): Promise<MorePage | null> {
  const result = await getMyFeedback(list, toPageNumber(page)).catch(() => null);
  return result ? { items: <MyFeedbackItems items={result.items} />, hasMore: hasNextPage(result) } : null;
}
