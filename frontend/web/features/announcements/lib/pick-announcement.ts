import type { AnnouncementSurface, PublicAnnouncement } from "../types/announcement";

/** Most dismissed ids kept in the cookie; older ones drop off (their announcements have usually ended). */
const MAX_DISMISSED = 30;

export function parseDismissed(cookieValue: string | undefined): Set<string> {
  return new Set((cookieValue ?? "").split(".").filter((id) => /^[0-9a-f-]{36}$/i.test(id)));
}

export function addDismissed(cookieValue: string | undefined, id: string): string {
  const ids = [...parseDismissed(cookieValue)].filter((existing) => existing !== id);
  return [...ids, id].slice(-MAX_DISMISSED).join(".");
}

/**
 * The one announcement to show: the API returns them highest priority first, so this is the first one meant for this
 * visitor that they have not dismissed. On the website "guests" means signed out and "customers" signed in.
 */
export function pickAnnouncement(
  announcements: PublicAnnouncement[],
  {
    surface,
    signedIn,
    dismissed,
  }: { surface: AnnouncementSurface; signedIn: boolean; dismissed: Set<string> },
): PublicAnnouncement | null {
  return (
    announcements.find((a) => {
      if (a.isDismissible && dismissed.has(a.id)) return false;
      if (surface === "provider") return a.audience === "everyone" || a.audience === "providers";
      if (a.audience === "guests") return !signedIn;
      if (a.audience === "customers") return signedIn;
      return a.audience === "everyone";
    }) ?? null
  );
}
