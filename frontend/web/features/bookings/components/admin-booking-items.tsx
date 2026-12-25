import { getLocale, getTranslations } from "next-intl/server";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { formatDateTime } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import { formatBookingDate } from "../lib/dates";
import { adminBookingPath } from "../lib/paths";
import { toTimeSlot, type AdminBookingListItem } from "../types/booking";
import { BookingStatusBadge } from "./booking-status-badge";

/** One page of the admin booking list, as list items: the first page and each page loaded on scroll. */
export async function AdminBookingItems({ items }: { items: AdminBookingListItem[] }) {
  const [t, tBookings, locale] = await Promise.all([
    getTranslations("bookings.admin"),
    getTranslations("bookings"),
    getLocale(),
  ]);
  return items.map((item) => {
    const slot = toTimeSlot(item.timeSlot);
    return (
      <li key={item.id}>
        <Link
          href={adminBookingPath(item.id)}
          className="block rounded-(--radius-card) focus-visible:outline-2 focus-visible:outline-ring"
        >
          <Card className="flex flex-col gap-2 p-4 hover:bg-background">
            <div className="flex flex-wrap items-center gap-2 text-sm">
              <BookingStatusBadge status={item.status} />
              {item.overdue && <Badge variant="danger">{t("overdue")}</Badge>}
              <span className="font-mono font-semibold">{item.code}</span>
              <span className="text-muted-foreground">
                {t("created", { date: formatDateTime(item.createdAt, locale) })}
              </span>
            </div>
            <div className="flex flex-col">
              <p className="font-semibold">{locale === "hi" ? item.serviceNameHi : item.serviceNameEn}</p>
              <p className="text-sm text-muted-foreground">
                {[
                  formatBookingDate(item.scheduledDate, locale),
                  slot ? tBookings(`slots.${slot}`) : null,
                  item.city,
                ]
                  .filter(Boolean)
                  .join(" · ")}
              </p>
            </div>
            <dl className="grid gap-1 text-sm sm:grid-cols-3">
              <div>
                <dt className="text-muted-foreground">{t("customer")}</dt>
                <dd>
                  {item.customerName ?? t("unnamed")} ·{" "}
                  <span className="whitespace-nowrap">{formatIndianPhone(item.customerPhone)}</span>
                </dd>
              </div>
              <div>
                <dt className="text-muted-foreground">{t("professional")}</dt>
                <dd>
                  {item.providerName ?? t("unnamed")} ·{" "}
                  <span className="whitespace-nowrap">{formatIndianPhone(item.providerPhone)}</span>
                </dd>
              </div>
              {item.totalPaise != null && (
                <div>
                  <dt className="text-muted-foreground">{t("total")}</dt>
                  <dd>{formatPaise(Number(item.totalPaise), locale)}</dd>
                </div>
              )}
            </dl>
          </Card>
        </Link>
      </li>
    );
  });
}
