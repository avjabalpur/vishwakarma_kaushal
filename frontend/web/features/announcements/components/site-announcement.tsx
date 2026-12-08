import { cookies } from "next/headers";
import { getCurrentUser } from "@/features/auth/server";
import { parseDismissed, pickAnnouncement } from "../lib/pick-announcement";
import { getActiveAnnouncements } from "../queries/get-announcements";
import { DISMISSED_COOKIE } from "../types/announcement";
import { AnnouncementBar } from "./announcement-bar";

/** The website's announcement banner: the top one for this visitor (signed in or not) that they have not dismissed. */
export async function SiteAnnouncement() {
  const [announcements, user, cookieStore] = await Promise.all([
    getActiveAnnouncements("site"),
    getCurrentUser(),
    cookies(),
  ]);
  const announcement = pickAnnouncement(announcements, {
    surface: "site",
    signedIn: Boolean(user),
    dismissed: parseDismissed(cookieStore.get(DISMISSED_COOKIE)?.value),
  });
  return announcement ? <AnnouncementBar announcement={announcement} /> : null;
}
