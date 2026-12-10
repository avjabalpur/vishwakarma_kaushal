import "server-only";
import { getServerApi } from "@/services/api/server-client";
import type { ProviderScheduleSettings } from "../types/booking";

/** The signed-in professional's jobs per slot and upcoming blocked days; null when unavailable. */
export async function getProviderSchedule(): Promise<ProviderScheduleSettings | null> {
  try {
    const { data } = await (await getServerApi()).GET("/api/v1/me/provider/schedule");
    return data ?? null;
  } catch {
    return null;
  }
}
