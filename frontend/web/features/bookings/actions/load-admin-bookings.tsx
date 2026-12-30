"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import { hasNextPage, toPageNumber } from "@/lib/paging";
import { AdminBookingItems } from "../components/admin-booking-items";
import { getAdminBookings, type AdminBookingFilters } from "../queries/get-admin-bookings";

/** The next page of the admin booking list, rendered; the API checks the admin's permission. Null on errors. */
export async function loadAdminBookings(
  filters: AdminBookingFilters,
  page: number,
): Promise<MorePage | null> {
  const result = await getAdminBookings({ ...filters, page: toPageNumber(page) });
  return result ? { items: <AdminBookingItems items={result.items} />, hasMore: hasNextPage(result) } : null;
}
