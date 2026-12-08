import type { NotificationItem } from "../types/notification";

/** API notification type → translation key under notifications.types. Unknown types get a generic line. */
const MESSAGE_KEYS = {
  "verification.under_review": "verification_under_review",
  "verification.approved": "verification_approved",
  "verification.rejected": "verification_rejected",
  "verification.changes_requested": "verification_changes_requested",
  "provider.suspended": "provider_suspended",
  "provider.reactivated": "provider_reactivated",
  "provider.photo_removed": "provider_photo_removed",
} as const;

type KnownType = keyof typeof MESSAGE_KEYS;
export type NotificationMessageKey = (typeof MESSAGE_KEYS)[KnownType] | "generic";

export type NotificationContent = {
  key: NotificationMessageKey;
  reason?: string;
  href?: string;
};

function isKnown(type: string): type is KnownType {
  return Object.hasOwn(MESSAGE_KEYS, type);
}

/** The API sends a type and data; the text is chosen here so it appears in the reader's language. */
export function notificationContent(item: NotificationItem): NotificationContent {
  if (!isKnown(item.type)) return { key: "generic" };

  const data = (item.data ?? {}) as Record<string, unknown>;
  const reason = typeof data.reason === "string" && data.reason.trim() ? data.reason : undefined;
  const href =
    item.type === "provider.photo_removed"
      ? "/provider/profile"
      : item.type.startsWith("provider.") || item.type === "verification.approved"
        ? "/provider"
        : "/provider/onboarding";
  return { key: MESSAGE_KEYS[item.type], reason, href };
}
