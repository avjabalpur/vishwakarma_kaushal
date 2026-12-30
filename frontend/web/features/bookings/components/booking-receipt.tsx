import { ArrowLeft } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import type { ReactNode } from "react";
import { Wordmark } from "@/components/shared/wordmark";
import { buttonVariants } from "@/components/ui/button";
import { providerNames } from "@/features/providers";
import { Link } from "@/i18n/navigation";
import { formatDate, formatDateTime } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import { formatBookingDate } from "../lib/dates";
import { creditPaise, offerDiscountPaise, payablePaise } from "../lib/offer";
import { bookingPath } from "../lib/paths";
import { toTimeSlot, type BookingDetail } from "../types/booking";
import { PrintButton } from "./print-button";

/**
 * Receipt of a completed booking for its customer: who did what, when and where, the final amount and the payments the
 * customer confirmed. Printed or saved as PDF from the browser (site header and footer are left out when printing).
 */
export async function BookingReceipt({ booking }: { booking: BookingDetail }) {
  const [t, tBookings, locale] = await Promise.all([
    getTranslations("bookings.receipt"),
    getTranslations("bookings"),
    getLocale(),
  ]);
  const money = (paise: number | string | null | undefined) => formatPaise(Number(paise ?? 0), locale);
  const total = Number(booking.totalPaise ?? 0);
  const paid = Number(booking.paidPaise);
  const discount = offerDiscountPaise(booking);
  const credit = creditPaise(booking);
  const payable = payablePaise(total, booking);
  const balance = Math.max(0, payable - paid);
  const offerName = booking.offer
    ? ((locale === "hi" ? booking.offer.nameHi : null) ?? booking.offer.nameEn)
    : null;
  const confirmed = booking.payments.filter((p) => p.status === "confirmed");
  const slot = toTimeSlot(booking.timeSlot);
  const serviceName = locale === "hi" ? booking.serviceNameHi : booking.serviceNameEn;
  const address = [booking.addressLine, booking.locality, booking.city, booking.pincode]
    .filter(Boolean)
    .join(", ");
  const visitCharge = Number(booking.visitChargePaise ?? 0);
  const method = (value: string) =>
    tBookings(
      `payments.methods.${value === "cash" || value === "upi" || value === "bank_transfer" ? value : "other"}`,
    );

  const professional = providerNames({
    accountType: booking.providerAccountType,
    businessName: booking.providerBusinessName,
    displayName: booking.providerName,
  });

  return (
    <div className="flex flex-col gap-5">
      <div className="flex flex-wrap items-center justify-between gap-3 print:hidden">
        <Link href={bookingPath("customer", booking.id)} className={buttonVariants({ variant: "ghost" })}>
          <ArrowLeft aria-hidden="true" />
          {t("back")}
        </Link>
        <PrintButton label={t("download")} />
      </div>
      <p className="text-sm text-muted-foreground print:hidden">{t("downloadHint")}</p>

      <article
        aria-labelledby="receipt-title"
        className="flex flex-col gap-6 rounded-(--radius-card) border border-border bg-surface p-5 sm:p-8 print:border-0 print:p-0"
      >
        <header className="flex flex-col gap-4 border-b border-border pb-5 sm:flex-row sm:items-start sm:justify-between">
          <Wordmark />
          <div className="flex flex-col gap-1 sm:text-right">
            <h1 id="receipt-title" className="text-xl font-bold">
              {t("title")}
            </h1>
            <p className="text-sm text-muted-foreground">{t("number", { code: booking.code })}</p>
            <p className="text-sm text-muted-foreground">
              {t("completedOn", { date: formatDate(booking.completedAt, locale) })}
            </p>
          </div>
        </header>

        <div className="grid gap-5 sm:grid-cols-2">
          <Party title={t("billedTo")}>
            <p className="font-semibold">{booking.customerName ?? "—"}</p>
            {booking.customerPhone && <p>{formatIndianPhone(booking.customerPhone)}</p>}
            {address && <p className="text-muted-foreground">{address}</p>}
          </Party>
          <Party title={t("professional")}>
            <p className="font-semibold">{professional.title || "—"}</p>
            {professional.owner && <p>{tBookings("detail.owner", { name: professional.owner })}</p>}
            {professional.businessName && <p>{professional.businessName}</p>}
            {booking.providerPhone && <p>{formatIndianPhone(booking.providerPhone)}</p>}
          </Party>
        </div>

        <dl className="grid gap-3 rounded-(--radius-control) bg-background p-4 text-sm sm:grid-cols-3 print:bg-transparent print:p-0">
          <Fact label={t("service")} value={serviceName} />
          <Fact
            label={t("scheduled")}
            value={[
              formatBookingDate(booking.scheduledDate, locale),
              slot ? tBookings(`slots.${slot}`) : null,
            ]
              .filter(Boolean)
              .join(" · ")}
          />
          <Fact label={t("completed")} value={formatDateTime(booking.completedAt, locale)} />
        </dl>

        <section aria-labelledby="receipt-charges" className="flex flex-col gap-2">
          <h2 id="receipt-charges" className="font-semibold">
            {t("charges")}
          </h2>
          <dl className="flex flex-col text-sm">
            <Line label={t("work")} value={money(booking.agreedAmountPaise)} />
            {booking.visitFeePaise != null && (
              <Line
                label={visitCharge === 0 ? t("visitWaived") : t("visitCharge")}
                value={money(visitCharge)}
              />
            )}
            <Line label={t("total")} value={money(total)} strong />
            {discount > 0 && (
              <Line label={t("offerDiscount", { name: offerName ?? "" })} value={`−${money(discount)}`} />
            )}
            {credit > 0 && <Line label={t("credit")} value={`−${money(credit)}`} />}
            {discount + credit > 0 && <Line label={t("payable")} value={money(payable)} strong />}
          </dl>
          {discount + credit > 0 && <p className="text-xs text-muted-foreground">{t("offerNote")}</p>}
        </section>

        <section aria-labelledby="receipt-payments" className="flex flex-col gap-2">
          <h2 id="receipt-payments" className="font-semibold">
            {t("payments")}
          </h2>
          {confirmed.length === 0 ? (
            <p className="text-sm text-muted-foreground">{t("noPayments")}</p>
          ) : (
            <table className="w-full text-sm">
              <thead>
                <tr className="border-b border-border text-left text-muted-foreground">
                  <th scope="col" className="py-2 font-medium">
                    {t("paymentDate")}
                  </th>
                  <th scope="col" className="py-2 font-medium">
                    {t("paymentMethod")}
                  </th>
                  <th scope="col" className="py-2 text-right font-medium">
                    {t("paymentAmount")}
                  </th>
                </tr>
              </thead>
              <tbody>
                {confirmed.map((payment) => (
                  <tr key={payment.id} className="border-b border-border">
                    <td className="py-2">{formatDate(payment.createdAt, locale)}</td>
                    <td className="py-2">{method(payment.method)}</td>
                    <td className="py-2 text-right">{money(payment.amountPaise)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          )}
          <dl className="flex flex-col text-sm">
            <Line label={t("paid")} value={money(paid)} />
            <Line label={t("balance")} value={money(balance)} strong />
          </dl>
        </section>

        <footer className="flex flex-col gap-1 border-t border-border pt-4 text-xs text-muted-foreground">
          <p>{t("note")}</p>
          <p>{t("generated", { date: formatDateTime(new Date().toISOString(), locale) })}</p>
        </footer>
      </article>
    </div>
  );
}

function Party({ title, children }: { title: string; children: ReactNode }) {
  return (
    <div className="flex flex-col gap-1 text-sm">
      <h2 className="text-xs font-semibold tracking-wide text-muted-foreground uppercase">{title}</h2>
      {children}
    </div>
  );
}

function Fact({ label, value }: { label: string; value: string }) {
  return (
    <div>
      <dt className="text-muted-foreground">{label}</dt>
      <dd className="font-medium">{value}</dd>
    </div>
  );
}

function Line({ label, value, strong = false }: { label: string; value: string; strong?: boolean }) {
  return (
    <div
      className={
        strong
          ? "flex justify-between gap-3 border-t border-border pt-2 text-base font-semibold"
          : "flex justify-between gap-3 py-1"
      }
    >
      <dt>{label}</dt>
      <dd className="shrink-0 whitespace-nowrap">{value}</dd>
    </div>
  );
}
