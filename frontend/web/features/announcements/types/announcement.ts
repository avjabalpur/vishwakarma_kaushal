import type { components } from "@/services/api/schema";

export type PublicAnnouncement = components["schemas"]["PublicAnnouncement"];
export type AdminAnnouncement = components["schemas"]["AdminAnnouncement"];
export type AnnouncementRequest = components["schemas"]["AnnouncementRequest"];

/** Where announcements show: the website or the professional panel. */
export type AnnouncementSurface = "site" | "provider";

export const ANNOUNCEMENT_TONES = ["info", "offer", "warning"] as const;
export type AnnouncementTone = (typeof ANNOUNCEMENT_TONES)[number];

export const ANNOUNCEMENT_AUDIENCES = ["everyone", "guests", "customers", "providers"] as const;
export type AnnouncementAudience = (typeof ANNOUNCEMENT_AUDIENCES)[number];

/** A city an announcement can be limited to (admin form). */
export type AnnouncementCity = { id: string; nameEn: string; nameHi: string };

/** Cache tag for the running announcements; cleared when an admin saves one. */
export const ANNOUNCEMENTS_TAG = "announcements";

/** Ids of announcements this browser dismissed (not personal data, read by the server to avoid a flash). */
export const DISMISSED_COOKIE = "vk_hidden_announcements";
