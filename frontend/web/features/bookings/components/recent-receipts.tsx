import { ReceiptIndianRupee } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { formatPaise } from "@/lib/format-money";
import { formatBookingDate } from "../lib/dates";
import { CUSTOMER_BOOKINGS_PATH } from "../lib/paths";
import { receiptPath } from "../lib/receipt";
import { getMyBookings } from "../queries/get-booking";

const SHOWN = 5;

/** The customer's latest completed bookings with links to their receipts. Reads the session: render inside <Suspense>. */
export async function RecentReceipts() {
  const [data, t, locale] = await Promise.all([
    getMyBookings(true, {}, 1),
    getTranslations("bookings.receipt"),
    getLocale(),
  ]);
  const completed = (data?.items ?? []).filter((b) => b.status === "completed").slice(0, SHOWN);

  return (
    <Card className="flex flex-col gap-4 p-5 sm:p-6">
      <div className="flex flex-wrap items-baseline justify-between gap-2">
        <h2 className="flex items-center gap-2 text-lg font-bold">
          <ReceiptIndianRupee className="size-5 text-primary" aria-hidden="true" />
          {t("recentTitle")}
        </h2>
        <Link
          href={{ pathname: CUSTOMER_BOOKINGS_PATH, query: { past: "true" } }}
          className="tap-area text-sm font-medium text-primary underline-offset-4 hover:underline"
        >
          {t("allPast")}
        </Link>
      </div>
      {completed.length === 0 ? (
        <p className="text-sm text-muted-foreground">{t("recentEmpty")}</p>
      ) : (
        <ul className="flex flex-col divide-y divide-border">
          {completed.map((booking) => (
            <li key={booking.id} className="flex flex-wrap items-center justify-between gap-3 py-3">
              <div className="min-w-0">
                <p className="font-medium">
                  {locale === "hi" ? booking.serviceNameHi : booking.serviceNameEn}
                </p>
                <p className="text-sm text-muted-foreground">
                  {[
                    `#${booking.code}`,
                    formatBookingDate(booking.scheduledDate, locale),
                    booking.totalPaise != null ? formatPaise(Number(booking.totalPaise), locale) : null,
                  ]
                    .filter(Boolean)
                    .join(" · ")}
                </p>
              </div>
              <Link
                href={receiptPath(booking.id)}
                className={buttonVariants({ variant: "outline" })}
                aria-label={t("openFor", { code: booking.code })}
              >
                {t("open")}
              </Link>
            </li>
          ))}
        </ul>
      )}
    </Card>
  );
}
