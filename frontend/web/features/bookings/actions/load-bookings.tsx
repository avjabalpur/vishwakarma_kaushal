"use server";

import type { MorePage } from "@/components/shared/infinite-list";
import { hasNextPage, toPageNumber } from "@/lib/paging";
import { BookingItems } from "../components/booking-list";
import { getMyBookings, getProviderBookings } from "../queries/get-booking";
import type { BookingViewer } from "../types/booking";

/** The next page of the signed-in customer's or professional's bookings, rendered. Null on errors. */
export async function loadBookings(
  viewer: BookingViewer,
  past: boolean,
  page: number,
): Promise<MorePage | null> {
  const pageNumber = toPageNumber(page);
  const result = await (viewer === "customer"
    ? getMyBookings(past === true, pageNumber)
    : getProviderBookings(past === true, pageNumber));
  return result
    ? {
        items: <BookingItems viewer={viewer === "customer" ? "customer" : "provider"} items={result.items} />,
        hasMore: hasNextPage(result),
      }
    : null;
}
