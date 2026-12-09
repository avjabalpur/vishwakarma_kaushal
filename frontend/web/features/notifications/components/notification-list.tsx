import { Bell } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { cn } from "@/lib/cn";
import { formatDateTime } from "@/lib/format-date";
import { notificationContent } from "../lib/notification-content";
import { getNotifications } from "../queries/get-notifications";
import { MarkAllReadButton } from "./mark-read-buttons";
import { NotificationCardLink } from "./notification-card-link";

/**
 * The signed-in user's notifications, newest first. Each one opens what it is about and is marked read when opened.
 * `pathname` is the page it is shown on (for paging).
 */
export async function NotificationList({ page, pathname }: { page?: number; pathname: string }) {
  const [list, t, tCommon, locale] = await Promise.all([
    getNotifications(page),
    getTranslations("notifications"),
    getTranslations("common"),
    getLocale(),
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
      <ul className="flex flex-col gap-3">
        {list.items.map((item) => {
          const content = notificationContent(item);
          const unread = !item.readAt;
          return (
            <li key={item.id}>
              <NotificationCardLink id={item.id} unread={unread} href={content.href}>
                <span className="flex min-w-0 gap-3">
                  <span
                    aria-hidden="true"
                    className={cn(
                      "mt-2 size-2 shrink-0 rounded-full",
                      unread ? "bg-accent" : "bg-transparent",
                    )}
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
                    <span className="text-xs text-muted-foreground">
                      {formatDateTime(item.createdAt, locale)}
                    </span>
                    {content.href && <span className="text-sm font-semibold text-primary">{t("open")}</span>}
                  </span>
                </span>
              </NotificationCardLink>
            </li>
          );
        })}
      </ul>
      <Pagination
        page={Number(list.page)}
        pageSize={Number(list.pageSize)}
        totalCount={Number(list.totalCount)}
        pathname={pathname}
      />
    </div>
  );
}
