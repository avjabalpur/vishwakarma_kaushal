import { CalendarCheck, CalendarClock, ChevronRight, MessageSquareQuote, SearchX } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { Badge } from "@/components/ui/badge";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatPaise } from "@/lib/format-money";
import { hasNextPage } from "@/lib/paging";
import { ListToolbar } from "@/components/shared/list-toolbar";
import type { ListParams } from "@/lib/list-query";
import { getSortOptions } from "@/lib/sort-options";
import { loadBookings } from "../actions/load-bookings";
import { formatBookingDate, indiaDate } from "../lib/dates";
import { bookingPath, CUSTOMER_BOOKINGS_PATH, PROVIDER_BOOKINGS_PATH } from "../lib/paths";
import { getMyBookings, getProviderBookings } from "../queries/get-booking";
import { toTimeSlot, type BookingListItem, type BookingViewer } from "../types/booking";
import { BookingStatusBadge } from "./booking-status-badge";

/**
 * Open or past bookings for the customer or the professional, with tabs, search and sort (in the URL); more load on scroll.
 * Render inside <Suspense>.
 */
export async function BookingList({
  viewer,
  past,
  list,
}: {
  viewer: BookingViewer;
  past: boolean;
  list: ListParams;
}) {
  const [data, sortOptions, t, tCommon] = await Promise.all([
    viewer === "customer" ? getMyBookings(past, list, 1) : getProviderBookings(past, list, 1),
    getSortOptions(past ? "myBookingsPast" : "myBookingsOpen"),
    getTranslations("bookings"),
    getTranslations("common"),
  ]);
  const base = viewer === "customer" ? CUSTOMER_BOOKINGS_PATH : PROVIDER_BOOKINGS_PATH;
  const filtered = Boolean(list.search || list.sort);

  // Tabs keep the search; each tab has its own sort choices.
  const tab = (isPast: boolean, label: string) => (
    <Link
      href={{
        pathname: base,
        query: { ...(isPast ? { past: "true" } : {}), ...(list.search ? { search: list.search } : {}) },
      }}
      aria-current={past === isPast ? "page" : undefined}
      className={cn(
        "flex h-10 items-center rounded-full px-4 text-sm font-medium",
        past === isPast
          ? "bg-primary text-primary-foreground"
          : "bg-surface text-foreground ring-1 ring-border hover:bg-background",
      )}
    >
      {label}
    </Link>
  );

  return (
    <div className="flex flex-col gap-4">
      <nav className="flex gap-2" aria-label={t("list.open")}>
        {tab(false, t("list.open"))}
        {tab(true, t("list.past"))}
      </nav>

      {data && (data.totalCount > 0 || filtered) && (
        <Card className="p-4">
          <ListToolbar
            key={`${past}-${JSON.stringify(list)}`}
            pathname={base}
            keep={{ past: past ? "true" : undefined }}
            initial={list}
            sortOptions={sortOptions}
            defaultLabel={tCommon(past ? "sort.newest" : "sort.scheduleSoonest")}
            searchHint={tCommon(
              viewer === "customer" ? "searchHints.myBookingsCustomer" : "searchHints.myBookingsProvider",
            )}
          />
        </Card>
      )}

      {!data ? (
        <p role="alert" className="text-sm text-danger-strong">
          {t("list.unavailable")}
        </p>
      ) : data.items.length === 0 && filtered ? (
        <EmptyState icon={<SearchX />} title={tCommon("noMatches")} />
      ) : data.items.length === 0 ? (
        <EmptyState
          icon={<CalendarCheck />}
          title={past ? t("list.emptyPast") : t("list.emptyOpen")}
          text={viewer === "customer" ? t("list.emptyCustomerText") : t("list.emptyProviderText")}
          action={
            viewer === "customer" ? (
              <Link href="/services" className={buttonVariants()}>
                {t("list.findProfessional")}
              </Link>
            ) : undefined
          }
        />
      ) : (
        <>
          <InfiniteList
            key={`${viewer}-${past}-${JSON.stringify(list)}`}
            className="flex flex-col gap-3"
            hasMore={hasNextPage(data)}
            loadMore={loadBookings.bind(null, viewer, past, list)}
          >
            <BookingItems viewer={viewer} items={data.items} />
          </InfiniteList>
        </>
      )}
    </div>
  );
}

/** One page of bookings, as list items: the first page and each page loaded on scroll. */
export async function BookingItems({ viewer, items }: { viewer: BookingViewer; items: BookingListItem[] }) {
  const [t, locale] = await Promise.all([getTranslations("bookings"), getLocale()]);
  // The confirmed slot, or the customer's times until one is confirmed.
  const when = (item: BookingListItem) => {
    const slots = (item.timeSlot ? [item.timeSlot] : item.preferredSlots).flatMap((s) => {
      const slot = toTimeSlot(s);
      return slot ? [t(`slots.${slot}`)] : [];
    });
    return [formatBookingDate(item.scheduledDate, locale), slots.join(", ")].filter(Boolean).join(" · ");
  };
  return items.map((item) => (
    <li key={item.id}>
      <Link
        href={bookingPath(viewer, item.id)}
        className="block rounded-(--radius-card) focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
      >
        <Card className="flex items-center gap-3 p-4 transition-colors hover:border-primary/40">
          <div className="flex min-w-0 flex-1 flex-col gap-1.5">
            <div className="flex flex-wrap items-center gap-2">
              <span className="font-semibold">
                {locale === "hi" ? item.serviceNameHi : item.serviceNameEn}
              </span>
              <BookingStatusBadge
                status={item.status}
                timeSuggestedTo={item.timeProposalWaiting ? viewer : undefined}
              />
            </div>
            <p className="text-sm text-muted-foreground">
              {[item.counterpartName, when(item), [item.locality, item.city].filter(Boolean).join(", ")]
                .filter(Boolean)
                .join(" · ")}
            </p>
            <div className="flex flex-wrap items-center gap-3 text-sm">
              <span className="text-muted-foreground">#{item.code}</span>
              {item.quotationWaiting && (
                <span className="flex items-center gap-1 font-medium text-foreground">
                  <MessageSquareQuote className="size-4 text-accent-hover" aria-hidden="true" />
                  {t("list.quotationWaiting")}
                </span>
              )}
              {item.timeProposalWaiting && (
                <span className="flex items-center gap-1 font-medium text-foreground">
                  <CalendarClock className="size-4 text-accent-hover" aria-hidden="true" />
                  {t("list.timeProposalWaiting")}
                </span>
              )}
              {item.expectedFinishDate &&
                (item.status === "confirmed" || item.status === "in_progress") &&
                item.expectedFinishDate < indiaDate(0) && (
                  <Badge variant="danger">{t("progress.overdue")}</Badge>
                )}
              {item.totalPaise != null && (
                <span className="font-medium">
                  {t("list.total", { amount: formatPaise(Number(item.totalPaise), locale) })}
                </span>
              )}
            </div>
          </div>
          <ChevronRight className="size-5 shrink-0 text-muted-foreground" aria-hidden="true" />
        </Card>
      </Link>
    </li>
  ));
}
