import "server-only";
import { getServerApi } from "@/services/api/server-client";
import type { AdminPromoLink } from "../types/promo-link";

/** Every promotion QR code with scan counts, or null without permission. */
export async function getAdminPromoLinks(): Promise<AdminPromoLink[] | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/promo-links");
  return data ?? null;
}
