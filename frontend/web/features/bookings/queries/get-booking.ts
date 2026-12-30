import "server-only";
import { getServerApi } from "@/services/api/server-client";
import { readOrThrow } from "@/services/api/unavailable";
import type { ListParams } from "@/lib/list-query";
import type { BookingDetail, BookingListItem } from "../types/booking";

/** One booking for its customer or professional; null when not found or not theirs. Throws when the API is unavailable. */
export async function getBooking(id: string): Promise<BookingDetail | null> {
  const api = await getServerApi();
  return readOrThrow(() => api.GET("/api/v1/bookings/{id}", { params: { path: { id } } }));
}

export type BookingPage = { items: BookingListItem[]; page: number; pageSize: number; totalCount: number };

/** The signed-in customer's bookings: open ones, or finished and cancelled ones (past). */
export async function getMyBookings(
  past: boolean,
  list: ListParams,
  page: number,
): Promise<BookingPage | null> {
  try {
    const { data } = await (
      await getServerApi()
    ).GET("/api/v1/me/bookings", { params: { query: { past, ...list, page } } });
    return data ? toPage(data) : null;
  } catch {
    return null;
  }
}

/** The signed-in professional's bookings. */
export async function getProviderBookings(
  past: boolean,
  list: ListParams,
  page: number,
): Promise<BookingPage | null> {
  try {
    const { data } = await (
      await getServerApi()
    ).GET("/api/v1/me/provider/bookings", {
      params: { query: { past, ...list, page } },
    });
    return data ? toPage(data) : null;
  } catch {
    return null;
  }
}

function toPage(data: {
  items: BookingListItem[];
  page: number | string;
  pageSize: number | string;
  totalCount: number | string;
}) {
  return {
    items: data.items,
    page: Number(data.page),
    pageSize: Number(data.pageSize),
    totalCount: Number(data.totalCount),
  };
}
