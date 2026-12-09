import { Bell } from "lucide-react";
import { getTranslations } from "next-intl/server";
import { getCurrentUser } from "@/features/auth/server";
import { Link } from "@/i18n/navigation";
import { getNotifications } from "../queries/get-notifications";

/**
 * Bell for a panel's top bar: opens the notifications page and shows how many are unread. Takes the bar's text
 * colour, so it works on the dark phone bar and the light desktop bar. Reads the session: render inside <Suspense>.
 */
export async function NotificationBell({ href }: { href: string }) {
  // Signed-out visitors get no bell (and no API call for notifications).
  if (!(await getCurrentUser())) return null;
  const [list, t] = await Promise.all([
    getNotifications().catch(() => null),
    getTranslations("notifications"),
  ]);
  if (!list) return null; // the API is unavailable
  const unread = Number(list.unreadCount ?? 0);
  const label = unread > 0 ? `${t("title")}: ${t("unread", { count: unread })}` : t("title");

  return (
    <Link
      href={href}
      aria-label={label}
      className="relative grid size-11 place-items-center rounded-full hover:bg-current/10 focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
    >
      <Bell className="size-5" aria-hidden="true" />
      {unread > 0 && (
        <span
          aria-hidden="true"
          className="absolute top-1.5 right-1.5 grid h-4 min-w-4 place-items-center rounded-full bg-accent px-1 text-[10px] leading-none font-bold text-navy-900"
        >
          {unread > 9 ? "9+" : unread}
        </span>
      )}
    </Link>
  );
}
