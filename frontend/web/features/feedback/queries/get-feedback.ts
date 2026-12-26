import "server-only";
import { getServerApi } from "@/services/api/server-client";
import type { ListParams } from "@/lib/list-query";
import type { AdminFeedback, FeedbackPage, MyFeedback } from "../types/feedback";

type RawPage<T> = {
  items: T[];
  page: number | string;
  pageSize: number | string;
  totalCount: number | string;
};

const toPage = <T>(data: RawPage<T>): FeedbackPage<T> => ({
  items: data.items,
  page: Number(data.page),
  pageSize: Number(data.pageSize),
  totalCount: Number(data.totalCount),
});

/** The signed-in person's feedback with the answers, newest first; null when signed out or the API is unavailable. */
export async function getMyFeedback(
  list: ListParams = {},
  page?: number,
): Promise<FeedbackPage<MyFeedback> | null> {
  try {
    const { data } = await (
      await getServerApi()
    ).GET("/api/v1/me/feedback", { params: { query: { ...list, page } } });
    return data ? toPage(data) : null;
  } catch {
    return null;
  }
}

export type AdminFeedbackFilters = ListParams & { status?: string; kind?: string; page?: number };

/** All feedback for admins; null without permission or when the API is unavailable. */
export async function getAdminFeedback(
  filters: AdminFeedbackFilters,
): Promise<FeedbackPage<AdminFeedback> | null> {
  try {
    const { data } = await (
      await getServerApi()
    ).GET("/api/v1/admin/feedback", {
      params: { query: { ...filters } },
    });
    return data ? toPage(data) : null;
  } catch {
    return null;
  }
}
