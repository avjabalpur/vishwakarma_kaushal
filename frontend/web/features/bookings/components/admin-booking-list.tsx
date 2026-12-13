import { CalendarCheck } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { formatDateTime } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import { formatBookingDate } from "../lib/dates";
import { ADMIN_BOOKINGS_PATH, adminBookingPath } from "../lib/paths";
import { getAdminBookings, type AdminBookingFilters } from "../queries/get-admin-bookings";
import { toTimeSlot } from "../types/booking";
import { AdminBookingFilter } from "./admin-booking-filter";
import { BookingStatusBadge } from "./booking-status-badge";

/** Every booking for admins, newest first, with search and status filter (in the URL). */
export async function AdminBookingList({ filters }: { filters: AdminBookingFilters }) {
  const [result, t, tBookings, tCommon, locale] = await Promise.all([
    getAdminBookings(filters),
    getTranslations("bookings.admin"),
    getTranslations("bookings"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  const query: Record<string, string> = {};
  if (filters.search) query.search = filters.search;
  if (filters.status) query.status = filters.status;

  return (
    <div className="flex flex-col gap-5">
      <Card className="p-4">
        <AdminBookingFilter initial={{ search: filters.search, status: filters.status }} />
      </Card>

      {result.items.length === 0 ? (
        <EmptyState icon={<CalendarCheck />} title={t("empty")} />
      ) : (
        <ul className="flex flex-col gap-3">
          {result.items.map((item) => {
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
                      <span className="font-mono font-semibold">{item.code}</span>
                      <span className="text-muted-foreground">
                        {t("created", { date: formatDateTime(item.createdAt, locale) })}
                      </span>
                    </div>
                    <p className="font-semibold">
                      {locale === "hi" ? item.serviceNameHi : item.serviceNameEn}
                      <span className="font-normal text-muted-foreground">
                        {" · "}
                        {[
                          formatBookingDate(item.scheduledDate, locale),
                          slot ? tBookings(`slots.${slot}`) : null,
                          item.city,
                        ]
                          .filter(Boolean)
                          .join(" · ")}
                      </span>
                    </p>
                    <dl className="grid gap-1 text-sm sm:grid-cols-3">
                      <div>
                        <dt className="text-muted-foreground">{t("customer")}</dt>
                        <dd>
                          {item.customerName ?? t("unnamed")} · {formatIndianPhone(item.customerPhone)}
                        </dd>
                      </div>
                      <div>
                        <dt className="text-muted-foreground">{t("professional")}</dt>
                        <dd>
                          {item.providerName ?? t("unnamed")} · {formatIndianPhone(item.providerPhone)}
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
          })}
        </ul>
      )}

      <Pagination
        page={result.page}
        pageSize={result.pageSize}
        totalCount={result.totalCount}
        pathname={ADMIN_BOOKINGS_PATH}
        query={query}
      />
    </div>
  );
}
