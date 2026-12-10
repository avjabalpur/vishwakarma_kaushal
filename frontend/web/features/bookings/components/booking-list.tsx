import { CalendarCheck, CalendarClock, ChevronRight, MessageSquareQuote } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { Badge } from "@/components/ui/badge";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatPaise } from "@/lib/format-money";
import { formatBookingDate, indiaDate } from "../lib/dates";
import { bookingPath, CUSTOMER_BOOKINGS_PATH, PROVIDER_BOOKINGS_PATH } from "../lib/paths";
import { getMyBookings, getProviderBookings } from "../queries/get-booking";
import { toTimeSlot, type BookingListItem, type BookingViewer } from "../types/booking";
import { BookingStatusBadge } from "./booking-status-badge";

/** Open or past bookings for the customer or the professional, with tabs and pages. Render inside <Suspense>. */
export async function BookingList({
  viewer,
  past,
  page,
}: {
  viewer: BookingViewer;
  past: boolean;
  page: number;
}) {
  const [data, t, locale] = await Promise.all([
    viewer === "customer" ? getMyBookings(past, page) : getProviderBookings(past, page),
    getTranslations("bookings"),
    getLocale(),
  ]);
  const base = viewer === "customer" ? CUSTOMER_BOOKINGS_PATH : PROVIDER_BOOKINGS_PATH;
  // The confirmed slot, or the customer's times until one is confirmed.
  const when = (item: BookingListItem) => {
    const slots = (item.timeSlot ? [item.timeSlot] : item.preferredSlots).flatMap((s) => {
      const slot = toTimeSlot(s);
      return slot ? [t(`slots.${slot}`)] : [];
    });
    return [formatBookingDate(item.scheduledDate, locale), slots.join(", ")].filter(Boolean).join(" · ");
  };

  const tab = (isPast: boolean, label: string) => (
    <Link
      href={isPast ? { pathname: base, query: { past: "true" } } : base}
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

      {!data ? (
        <p role="alert" className="text-sm text-danger">
          {t("list.unavailable")}
        </p>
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
          <ul className="flex flex-col gap-3">
            {data.items.map((item) => (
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
                        <BookingStatusBadge status={item.status} />
                      </div>
                      <p className="text-sm text-muted-foreground">
                        {[
                          item.counterpartName,
                          when(item),
                          [item.locality, item.city].filter(Boolean).join(", "),
                        ]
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
            ))}
          </ul>
          <Pagination
            page={data.page}
            pageSize={data.pageSize}
            totalCount={data.totalCount}
            pathname={base}
            query={{ past: past ? "true" : undefined }}
          />
        </>
      )}
    </div>
  );
}
