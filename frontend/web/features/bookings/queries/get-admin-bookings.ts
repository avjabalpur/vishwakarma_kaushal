import "server-only";
import { getServerApi } from "@/services/api/server-client";
import type { ListParams } from "@/lib/list-query";
import type { AdminBookingListItem, AdminBookingView } from "../types/booking";

export const ADMIN_BOOKING_VIEWS = ["current", "upcoming", "past", "all"] as const;
export type AdminBookingViewName = (typeof ADMIN_BOOKING_VIEWS)[number];
export type AdminBookingFilters = ListParams & {
  view: AdminBookingViewName;
  status?: string;
  page?: number;
};
export type AdminBookingCounts = { current: number; upcoming: number; past: number; overdue: number };
export type AdminBookingPage = {
  items: AdminBookingListItem[];
  page: number;
  pageSize: number;
  totalCount: number;
};

/** Every booking for admins, newest first; null without permission or when the API is unavailable. */
export async function getAdminBookings(filters: AdminBookingFilters): Promise<AdminBookingPage | null> {
  try {
    const { data } = await (
      await getServerApi()
    ).GET("/api/v1/admin/bookings", {
      params: {
        query: {
          view: filters.view === "all" ? undefined : filters.view,
          status: filters.status,
          search: filters.search,
          sort: filters.sort,
          dir: filters.dir,
          page: filters.page,
        },
      },
    });
    return data
      ? {
          items: data.items,
          page: Number(data.page),
          pageSize: Number(data.pageSize),
          totalCount: Number(data.totalCount),
        }
      : null;
  } catch {
    return null;
  }
}

/** How many bookings are current, upcoming, past and overdue; null without permission or on API errors. */
export async function getAdminBookingCounts(): Promise<AdminBookingCounts | null> {
  try {
    const { data } = await (await getServerApi()).GET("/api/v1/admin/bookings/counts");
    return data
      ? {
          current: Number(data.current),
          upcoming: Number(data.upcoming),
          past: Number(data.past),
          overdue: Number(data.overdue),
        }
      : null;
  } catch {
    return null;
  }
}

/** One booking with contacts and history for admins; null when not found, without permission, or on API errors. */
export async function getAdminBooking(id: string): Promise<AdminBookingView | null> {
  try {
    const { data } = await (
      await getServerApi()
    ).GET("/api/v1/admin/bookings/{id}", { params: { path: { id } } });
    return data ?? null;
  } catch {
    return null;
  }
}
