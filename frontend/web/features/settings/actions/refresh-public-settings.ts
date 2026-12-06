"use server";

import { updateTag } from "next/cache";
import { getCurrentUser } from "@/features/auth/server";
import { PUBLIC_SETTINGS_TAG } from "../types/public-settings";

/**
 * Clears the cached public settings after an admin saved one, so the site shows the new value immediately.
 * The change itself is made (and authorized) by the API; this only refreshes the web cache.
 */
export async function refreshPublicSettings(): Promise<void> {
  const user = await getCurrentUser();
  if (!user?.permissions.includes("settings.manage")) return;
  updateTag(PUBLIC_SETTINGS_TAG);
}
