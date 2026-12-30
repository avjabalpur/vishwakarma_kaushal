"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import type { ListParams } from "@/lib/list-query";
import { hasNextPage, toPageNumber } from "@/lib/paging";
import { BookingItems } from "../components/booking-list";
import { getMyBookings, getProviderBookings } from "../queries/get-booking";
import type { BookingViewer } from "../types/booking";

/** The next page of the signed-in customer's or professional's bookings, rendered. Null on errors. */
export async function loadBookings(
  viewer: BookingViewer,
  past: boolean,
  list: ListParams,
  page: number,
): Promise<MorePage | null> {
  const pageNumber = toPageNumber(page);
  const result = await (viewer === "customer"
    ? getMyBookings(past === true, list, pageNumber)
    : getProviderBookings(past === true, list, pageNumber));
  return result
    ? {
        items: <BookingItems viewer={viewer === "customer" ? "customer" : "provider"} items={result.items} />,
        hasMore: hasNextPage(result),
      }
    : null;
}
