"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import { hasNextPage, toPageNumber } from "@/lib/paging";
import { NotificationItems } from "../components/notification-list";
import { getNotifications } from "../queries/get-notifications";

/** The next page of the signed-in user's notifications, rendered. Null on errors. */
export async function loadNotifications(page: number): Promise<MorePage | null> {
  const result = await getNotifications(toPageNumber(page)).catch(() => null);
  return result ? { items: <NotificationItems items={result.items} />, hasMore: hasNextPage(result) } : null;
}
