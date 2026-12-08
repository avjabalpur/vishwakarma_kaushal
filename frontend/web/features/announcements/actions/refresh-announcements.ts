"use server";

import { updateTag } from "next/cache";
import { getCurrentUser } from "@/features/auth/server";
import { ANNOUNCEMENTS_TAG } from "../types/announcement";

/**
 * Clears the cached announcements after an admin saved one, so the site shows the change immediately.
 * The change itself is made (and authorized) by the API; this only refreshes the web cache.
 */
export async function refreshAnnouncements(): Promise<void> {
  const user = await getCurrentUser();
  if (!user?.permissions.includes("announcements.manage")) return;
  updateTag(ANNOUNCEMENTS_TAG);
}
