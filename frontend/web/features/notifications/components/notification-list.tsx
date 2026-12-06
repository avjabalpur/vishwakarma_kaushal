import { Bell } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDateTime } from "@/lib/format-date";
import { notificationContent } from "../lib/notification-content";
import { getNotifications } from "../queries/get-notifications";
import { MarkAllReadButton, MarkReadButton } from "./mark-read-buttons";

/** The signed-in user's notifications, newest first. `pathname` is the page it is shown on (for paging). */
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
              <Card
                className={cn(
                  "flex flex-col gap-2 p-4 sm:flex-row sm:items-start sm:justify-between",
                  unread && "border-accent/60 bg-accent-soft/40",
                )}
              >
                <div className="flex min-w-0 gap-3">
                  <span
                    aria-hidden="true"
                    className={cn(
                      "mt-2 size-2 shrink-0 rounded-full",
                      unread ? "bg-accent" : "bg-transparent",
                    )}
                  />
                  <div className="flex min-w-0 flex-col gap-1">
                    <p className={cn(unread && "font-semibold")}>
                      {unread && <span className="sr-only">{t("unreadLabel")}: </span>}
                      {t(`types.${content.key}`)}
                    </p>
                    {content.reason && (
                      <p className="text-sm text-muted-foreground">
                        {t("reason", { reason: content.reason })}
                      </p>
                    )}
                    <p className="text-xs text-muted-foreground">{formatDateTime(item.createdAt, locale)}</p>
                    {content.href && (
                      <Link
                        href={content.href}
                        className="text-sm font-semibold text-primary underline-offset-4 hover:underline"
                      >
                        {t("open")}
                      </Link>
                    )}
                  </div>
                </div>
                {unread && (
                  <div className="self-end sm:self-start">
                    <MarkReadButton id={item.id} />
                  </div>
                )}
              </Card>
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
