import "server-only";
import { cacheLife, cacheTag } from "next/cache";
import { getServerApi } from "@/services/api/server-client";
import { publicApi } from "@/services/api/public-client";
import {
  ANNOUNCEMENTS_TAG,
  type AdminAnnouncement,
  type AnnouncementSurface,
  type PublicAnnouncement,
} from "../types/announcement";

/**
 * Announcements running now on a surface (and for a city, when given). The same for every visitor, so cached;
 * an admin's save clears the tag at once, and start/end times take effect within a few minutes.
 */
export async function getActiveAnnouncements(
  surface: AnnouncementSurface,
  regionId?: string,
): Promise<PublicAnnouncement[]> {
  "use cache";
  cacheLife("minutes");
  cacheTag(ANNOUNCEMENTS_TAG);
  const { data } = await publicApi.GET("/api/v1/announcements", {
    params: { query: regionId ? { surface, regionId } : { surface } },
  });
  return data ?? [];
}

/** Every announcement for the admin page, or null without permission. */
export async function getAdminAnnouncements(): Promise<AdminAnnouncement[] | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/announcements");
  return data ?? null;
}
