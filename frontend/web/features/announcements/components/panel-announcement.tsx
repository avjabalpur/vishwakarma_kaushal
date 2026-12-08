import { cookies } from "next/headers";
import { parseDismissed, pickAnnouncement } from "../lib/pick-announcement";
import { getActiveAnnouncements } from "../queries/get-announcements";
import { DISMISSED_COOKIE } from "../types/announcement";
import { AnnouncementBar } from "./announcement-bar";

/** The professional panel's announcement banner, including those for the professional's city. */
export async function PanelAnnouncement({ regionId }: { regionId?: string | null }) {
  const [announcements, cookieStore] = await Promise.all([
    getActiveAnnouncements("provider", regionId ?? undefined),
    cookies(),
  ]);
  const announcement = pickAnnouncement(announcements, {
    surface: "provider",
    signedIn: true,
    dismissed: parseDismissed(cookieStore.get(DISMISSED_COOKIE)?.value),
  });
  return announcement ? (
    <div className="overflow-hidden rounded-(--radius-card)">
      <AnnouncementBar announcement={announcement} />
    </div>
  ) : null;
}
