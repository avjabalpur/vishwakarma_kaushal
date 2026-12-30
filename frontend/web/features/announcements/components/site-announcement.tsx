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

/**
 * The same banner as part of the page's ready-made HTML, so it does not push the page down when the visitor's own
 * choice arrives. Only when the top announcement is for everyone; who is signed in is not known yet. The small script
 * runs before the first paint and hides it for a visitor who already dismissed it.
 */
export async function SiteAnnouncementFallback() {
  const announcement = (await getActiveAnnouncements("site").catch(() => []))[0];
  if (!announcement || announcement.audience !== "everyone") return null;
  const hideIfDismissed = `if(document.cookie.split("; ").some(function(c){return c.indexOf(${JSON.stringify(`${DISMISSED_COOKIE}=`)})===0&&c.indexOf(${JSON.stringify(announcement.id)})>0}))document.currentScript.parentElement.style.display="none"`;
  return (
    <div>
      {announcement.isDismissible && <script dangerouslySetInnerHTML={{ __html: hideIfDismissed }} />}
      <AnnouncementBar announcement={announcement} />
    </div>
  );
}
