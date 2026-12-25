import { Bell } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { cn } from "@/lib/cn";
import { formatDateTime } from "@/lib/format-date";
import { hasNextPage } from "@/lib/paging";
import { loadNotifications } from "../actions/load-notifications";
import { notificationContent } from "../lib/notification-content";
import { getNotifications } from "../queries/get-notifications";
import type { NotificationItem } from "../types/notification";
import { MarkAllReadButton } from "./mark-read-buttons";
import { NotificationCardLink } from "./notification-card-link";

/**
 * The signed-in user's notifications, newest first; more load on scroll. Each one opens what it is about and is marked
 * read when opened.
 */
export async function NotificationList() {
  const [list, t, tCommon] = await Promise.all([
    getNotifications(),
    getTranslations("notifications"),
    getTranslations("common"),
  ]);
  if (!list) return <EmptyState title={tCommon("tryAgain")} />;
  if (list.items.length === 0) return <EmptyState icon={<Bell />} title={t("empty")} text={t("emptyText")} />;

  return (
    <div className="flex flex-col gap-4">
      {Number(list.unreadCount) > 0 && (
        <div className="flex items-center justify-between gap-3">
          <p className="text-sm font-semibold">{t("unread", { count: Number(list.unreadCount) })}</p>
          <MarkAllReadButton />
        </div>
      )}
      <InfiniteList className="flex flex-col gap-3" hasMore={hasNextPage(list)} loadMore={loadNotifications}>
        <NotificationItems items={list.items} />
      </InfiniteList>
    </div>
  );
}

/** One page of notifications, as list items: the first page and each page loaded on scroll. */
export async function NotificationItems({ items }: { items: NotificationItem[] }) {
  const [t, locale] = await Promise.all([getTranslations("notifications"), getLocale()]);
  return items.map((item) => {
    const content = notificationContent(item);
    const unread = !item.readAt;
    return (
      <li key={item.id}>
        <NotificationCardLink id={item.id} unread={unread} href={content.href}>
          <span className="flex min-w-0 gap-3">
            <span
              aria-hidden="true"
              className={cn("mt-2 size-2 shrink-0 rounded-full", unread ? "bg-accent" : "bg-transparent")}
            />
            <span className="flex min-w-0 flex-col gap-1">
              <span className={cn("text-foreground", unread && "font-semibold")}>
                {unread && <span className="sr-only">{t("unreadLabel")}: </span>}
                {t(`types.${content.key}`)}
              </span>
              {content.reason && (
                <span className="text-sm text-muted-foreground">
                  {t("reason", { reason: content.reason })}
                </span>
              )}
              <span className="text-xs text-muted-foreground">{formatDateTime(item.createdAt, locale)}</span>
              {content.href && <span className="text-sm font-semibold text-primary">{t("open")}</span>}
            </span>
          </span>
        </NotificationCardLink>
      </li>
    );
  });
}
