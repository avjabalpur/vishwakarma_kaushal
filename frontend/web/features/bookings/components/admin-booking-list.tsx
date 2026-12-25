import { CalendarCheck } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDateTime } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import { formatBookingDate } from "../lib/dates";
import { ADMIN_BOOKINGS_PATH, adminBookingPath } from "../lib/paths";
import {
  ADMIN_BOOKING_VIEWS,
  getAdminBookingCounts,
  getAdminBookings,
  type AdminBookingFilters,
} from "../queries/get-admin-bookings";
import { toTimeSlot } from "../types/booking";
import { AdminBookingFilter } from "./admin-booking-filter";
import { BookingStatusBadge } from "./booking-status-badge";

/**
 * Bookings for admins in tabs: current (in progress, or due today or overdue), upcoming and past, sorted by schedule,
 * or all (newest first), with counts, search and status filter (in the URL). Overdue bookings are marked.
 */
export async function AdminBookingList({ filters }: { filters: AdminBookingFilters }) {
  const [result, counts, t, tBookings, tCommon, locale] = await Promise.all([
    getAdminBookings(filters),
    getAdminBookingCounts(),
    getTranslations("bookings.admin"),
    getTranslations("bookings"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  const query: Record<string, string> = {};
  if (filters.view !== "current") query.view = filters.view;
  if (filters.search) query.search = filters.search;
  if (filters.status) query.status = filters.status;
  const count = (view: (typeof ADMIN_BOOKING_VIEWS)[number]) =>
    counts == null ? null : view === "all" ? counts.current + counts.upcoming + counts.past : counts[view];

  return (
    <div className="flex flex-col gap-5">
      <nav aria-label={t("views.label")} className="-mx-1 flex gap-2 overflow-x-auto px-1 pb-1">
        {ADMIN_BOOKING_VIEWS.map((view) => (
          <Link
            key={view}
            href={{ pathname: ADMIN_BOOKINGS_PATH, query: view === "current" ? {} : { view } }}
            aria-current={view === filters.view ? "page" : undefined}
            className={cn(
              "flex h-10 shrink-0 items-center gap-2 rounded-full border px-4 text-sm font-medium whitespace-nowrap",
              view === filters.view
                ? "border-primary bg-primary text-primary-foreground"
                : "border-border bg-surface hover:bg-background",
            )}
          >
            {t(`views.${view}`)}
            {count(view) != null && <span className="tabular-nums opacity-80">{count(view)}</span>}
          </Link>
        ))}
      </nav>
      {counts != null && counts.overdue > 0 && (
        <p className="text-sm font-medium text-danger">{t("views.overdueNote", { count: counts.overdue })}</p>
      )}
      <Card className="p-4">
        <AdminBookingFilter
          view={filters.view}
          initial={{ search: filters.search, status: filters.status }}
        />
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
                      {item.overdue && <Badge variant="danger">{t("overdue")}</Badge>}
                      <span className="font-mono font-semibold">{item.code}</span>
                      <span className="text-muted-foreground">
                        {t("created", { date: formatDateTime(item.createdAt, locale) })}
                      </span>
                    </div>
                    <div className="flex flex-col">
                      <p className="font-semibold">
                        {locale === "hi" ? item.serviceNameHi : item.serviceNameEn}
                      </p>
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
