import "server-only";
import { getServerApi } from "@/services/api/server-client";
import type { ListParams } from "@/lib/list-query";
import type { AdminComplaint, BookingComplaint } from "../types/complaint";

/** The signed-in customer's complaints about one booking, newest first; null when the API is unavailable. */
export async function getBookingComplaints(bookingId: string): Promise<BookingComplaint[] | null> {
  try {
    const { data } = await (
      await getServerApi()
    ).GET("/api/v1/bookings/{bookingId}/complaints", { params: { path: { bookingId } } });
    return data ?? null;
  } catch {
    return null;
  }
}

export type AdminComplaintFilters = ListParams & { status?: string; page?: number };
export type AdminComplaintPage = {
  items: AdminComplaint[];
  page: number;
  pageSize: number;
  totalCount: number;
};

/** The admin queue; null without permission or when the API is unavailable. */
export async function getAdminComplaints(filters: AdminComplaintFilters): Promise<AdminComplaintPage | null> {
  try {
    const { data } = await (
      await getServerApi()
    ).GET("/api/v1/admin/complaints", { params: { query: { ...filters } } });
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
