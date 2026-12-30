import "server-only";
import { connection } from "next/server";
import { publicApi } from "@/services/api/public-client";
import { getServerApi } from "@/services/api/server-client";
import type { ListParams } from "@/lib/list-query";
import type { AdminReview, ProviderReview, ReviewPage } from "../types/review";

type RawPage<T> = {
  items: T[];
  page: number | string;
  pageSize: number | string;
  totalCount: number | string;
};

const toPage = <T>(data: RawPage<T>): ReviewPage<T> => ({
  items: data.items,
  page: Number(data.page),
  pageSize: Number(data.pageSize),
  totalCount: Number(data.totalCount),
});

/** What customers said about a professional, newest first unless sorted; null when the API is unavailable. */
export async function getProviderReviews(
  providerId: string,
  list: ListParams = {},
  page = 1,
): Promise<ReviewPage<ProviderReview> | null> {
  // Request-time data: reviews arrive at any moment.
  await connection();
  try {
    const { data } = await publicApi.GET("/api/v1/providers/{id}/reviews", {
      params: { path: { id: providerId }, query: { sort: list.sort, dir: list.dir, page } },
      cache: "no-store",
    });
    return data ? toPage(data) : null;
  } catch {
    return null;
  }
}

export type AdminReviewFilters = ListParams & { status?: string; author?: string; page?: number };

/** All reviews for moderation; null without permission or when the API is unavailable. */
export async function getAdminReviews(filters: AdminReviewFilters): Promise<ReviewPage<AdminReview> | null> {
  try {
    const { data } = await (
      await getServerApi()
    ).GET("/api/v1/admin/reviews", {
      params: { query: { ...filters } },
    });
    return data ? toPage(data) : null;
  } catch {
    return null;
  }
}
