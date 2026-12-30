import { getLocale, getTranslations } from "next-intl/server";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDate } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { PROVIDER_PAYMENTS_PATH } from "../lib/paths";
import { daysUntil } from "../lib/today";
import { getMyCommission } from "../queries/get-commission";

/**
 * A line at the top of the professional panel: new bookings paused while an amount is overdue, or a reminder from
 * the reminder window (the setting commission.warning_days) before the next amount is due. Nothing otherwise.
 */
export async function CommissionBanner() {
  const summary = await getMyCommission();
  if (!summary) return null;

  const [t, locale] = await Promise.all([getTranslations("commission"), getLocale()]);
  const money = (paise: number | string) => formatPaise(Number(paise), locale);
  const dueSoon =
    summary.nextDueOn != null && daysUntil(summary.nextDueOn) <= Number(summary.rule.warningDays);
  if (!summary.blocked && !dueSoon) return null;

  return (
    <div
      role={summary.blocked ? "alert" : "status"}
      className={cn(
        "mb-5 flex flex-col gap-2 rounded-(--radius-card) p-4 text-sm sm:flex-row sm:items-center sm:justify-between",
        summary.blocked ? "bg-danger-soft text-danger-strong" : "bg-accent-soft text-foreground",
      )}
    >
      <p className="font-medium">
        {summary.blocked
          ? t("blocked", { amount: money(summary.overduePaise) })
          : t("dueSoon", {
              amount: money(summary.nextDuePaise),
              date: formatDate(summary.nextDueOn, locale),
            })}
      </p>
      <Link href={PROVIDER_PAYMENTS_PATH} className="tap-area shrink-0 font-semibold underline">
        {t("banner.open")}
      </Link>
    </div>
  );
}
