import "server-only";
import { getServerApi } from "@/services/api/server-client";
import { readOrThrow } from "@/services/api/unavailable";
import type { NotificationList } from "../types/notification";

/** The signed-in user's notifications; null when signed out. Throws when the API is unavailable. */
export async function getNotifications(page?: number): Promise<NotificationList | null> {
  const api = await getServerApi();
  return readOrThrow(() => api.GET("/api/v1/me/notifications", { params: { query: { page } } }));
}
