import "server-only";
import { getServerApi } from "@/services/api/server-client";
import type { NotificationList } from "../types/notification";

export async function getNotifications(page?: number): Promise<NotificationList | null> {
  const { data } = await (
    await getServerApi()
  ).GET("/api/v1/me/notifications", {
    params: { query: { page } },
  });
  return data ?? null;
}
