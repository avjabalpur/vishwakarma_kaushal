import { CalendarCheck } from "lucide-react";
import { getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { keepListQuery } from "@/lib/list-query";
import { hasNextPage } from "@/lib/paging";
import { getSortOptions } from "@/lib/sort-options";
import { loadAdminBookings } from "../actions/load-admin-bookings";
import { ADMIN_BOOKINGS_PATH } from "../lib/paths";
import {
  ADMIN_BOOKING_VIEWS,
  getAdminBookingCounts,
  getAdminBookings,
  type AdminBookingFilters,
} from "../queries/get-admin-bookings";
import { AdminBookingFilter } from "./admin-booking-filter";
import { AdminBookingItems } from "./admin-booking-items";

/**
 * Bookings for admins in tabs: current (in progress, or due today or overdue), upcoming and past, sorted by schedule,
 * or all (newest first), with counts, search and status filter (in the URL). Overdue bookings are marked; further pages
 * load as the admin scrolls. A search looks in all of them; the tabs keep it, to narrow it down.
 */
export async function AdminBookingList({ filters }: { filters: AdminBookingFilters }) {
  const [result, counts, sortOptions, t, tCommon] = await Promise.all([
    getAdminBookings(filters),
    getAdminBookingCounts(),
    getSortOptions("bookings"),
    getTranslations("bookings.admin"),
    getTranslations("common"),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  const filterQuery = {
    ...keepListQuery(filters),
    ...(filters.status ? { status: filters.status } : {}),
  };
  const count = (view: (typeof ADMIN_BOOKING_VIEWS)[number]) =>
    counts == null ? null : view === "all" ? counts.current + counts.upcoming + counts.past : counts[view];

  return (
    <div className="flex flex-col gap-5">
      <nav aria-label={t("views.label")} className="-mx-1 flex gap-2 overflow-x-auto px-1 pb-1">
        {ADMIN_BOOKING_VIEWS.map((view) => (
          <Link
            key={view}
            href={{ pathname: ADMIN_BOOKINGS_PATH, query: { ...filterQuery, view } }}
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
        <p className="text-sm font-medium text-danger-strong">
          {t("views.overdueNote", { count: counts.overdue })}
        </p>
      )}
      <Card className="p-4">
        <AdminBookingFilter
          view={filters.view}
          initial={{ search: filters.search, status: filters.status, sort: filters.sort, dir: filters.dir }}
          sortOptions={sortOptions}
        />
      </Card>

      {result.items.length === 0 ? (
        <EmptyState icon={<CalendarCheck />} title={t("empty")} />
      ) : (
        <InfiniteList
          key={JSON.stringify(filters)}
          className="flex flex-col gap-3"
          hasMore={hasNextPage(result)}
          loadMore={loadAdminBookings.bind(null, filters)}
        >
          <AdminBookingItems items={result.items} />
        </InfiniteList>
      )}
    </div>
  );
}
