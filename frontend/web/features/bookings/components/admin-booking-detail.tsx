import { ArrowLeft } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import type { ReactNode } from "react";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { formatDateTime } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import { adminBookingPhotoUrl } from "../lib/booking-photos";
import { formatBookingDate } from "../lib/dates";
import { creditPaise, offerDiscountPaise, payablePaise } from "../lib/offer";
import { ADMIN_BOOKINGS_PATH } from "../lib/paths";
import { BOOKING_STATUSES, toTimeSlot, type AdminBookingView } from "../types/booking";
import { AdminBookingTracker } from "./admin-booking-tracker";
import { AdminCancelBooking } from "./admin-cancel-booking";
import { BookingStatusBadge } from "./booking-status-badge";
import { BookingWorkerSection } from "./booking-worker";

const OPEN = new Set(["requested", "confirmed", "in_progress"]);

/**
 * One booking for an admin: what, when and where, both sides with phone numbers, the money (price, discounts,
 * payments), quotations, photos and the status history, with cancelling while it is open.
 */
export async function AdminBookingDetail({ view }: { view: AdminBookingView }) {
  const [t, tBookings, locale] = await Promise.all([
    getTranslations("bookings.admin"),
    getTranslations("bookings"),
    getLocale(),
  ]);
  const booking = view.booking;
  const money = (paise: number | string | null | undefined) => formatPaise(Number(paise ?? 0), locale);
  const slot = toTimeSlot(booking.timeSlot);
  const statusText = (value: string | null | undefined) =>
    value && (BOOKING_STATUSES as readonly string[]).includes(value)
      ? tBookings(`status.${value as (typeof BOOKING_STATUSES)[number]}`)
      : "—";
  const paymentMethod = (v: string) =>
    tBookings(`payments.methods.${v === "cash" || v === "upi" || v === "bank_transfer" ? v : "other"}`);
  const paymentStatus = (v: string) =>
    v === "pending" || v === "confirmed" || v === "disputed" ? tBookings(`payments.status.${v}`) : v;
  const quotationKind = (v: string) => tBookings(`quotation.kinds.${v === "extra" ? "extra" : "main"}`);
  const quotationStatus = (v: string) =>
    v === "submitted" || v === "accepted" || v === "declined" ? tBookings(`quotation.status.${v}`) : v;
  const total = booking.totalPaise == null ? null : Number(booking.totalPaise);
  const address = [booking.addressLine, booking.locality, booking.city, booking.pincode]
    .filter(Boolean)
    .join(", ");

  return (
    <div className="flex flex-col gap-5">
      <Link href={ADMIN_BOOKINGS_PATH} className={`${buttonVariants({ variant: "ghost" })} self-start`}>
        <ArrowLeft aria-hidden="true" />
        {t("back")}
      </Link>

      <div className="flex flex-wrap items-center gap-3">
        <h1 className="font-mono text-2xl font-bold">{booking.code}</h1>
        <BookingStatusBadge status={booking.status} />
      </div>

      {booking.status === "cancelled" && booking.reason && (
        <p className="rounded-lg bg-background p-3 text-sm">
          {tBookings(
            `detail.cancelledBy.${booking.cancelledBy === "provider" ? "provider" : booking.cancelledBy === "admin" ? "admin" : "customer"}`,
          )}{" "}
          {booking.reason}
        </p>
      )}

      <AdminBookingTracker view={view} />

      <div className="grid gap-5 md:grid-cols-2">
        <Block title={t("service")}>
          <Row
            label={t("serviceName")}
            value={locale === "hi" ? booking.serviceNameHi : booking.serviceNameEn}
          />
          <Row
            label={t("when")}
            value={[
              formatBookingDate(booking.scheduledDate, locale),
              slot ? tBookings(`slots.${slot}`) : null,
            ]
              .filter(Boolean)
              .join(" · ")}
          />
          <Row label={t("where")} value={address || booking.city} />
          {booking.customerNote && <Row label={t("note")} value={booking.customerNote} />}
        </Block>

        <Block title={t("people")}>
          <div className="flex flex-col">
            <dt className="text-muted-foreground">{t("customer")}</dt>
            <dd>
              {booking.customerName ?? t("unnamed")}
              {booking.customerPhone && (
                <>
                  {" · "}
                  <span className="whitespace-nowrap">{formatIndianPhone(booking.customerPhone)}</span>
                </>
              )}
            </dd>
          </div>
          <div className="flex flex-col">
            <dt className="text-muted-foreground">{t("professional")}</dt>
            <dd>
              <Link
                href={`/admin/providers/${booking.providerId}`}
                className="tap-area font-medium text-primary underline"
              >
                {booking.providerBusinessName ?? booking.providerName ?? t("unnamed")}
              </Link>
              {booking.providerPhone && (
                <>
                  {" · "}
                  <span className="whitespace-nowrap">{formatIndianPhone(booking.providerPhone)}</span>
                </>
              )}
            </dd>
          </div>
        </Block>

        <Block title={t("money")}>
          <Row
            label={t("agreed")}
            value={booking.agreedAmountPaise == null ? t("notAgreed") : money(booking.agreedAmountPaise)}
          />
          {booking.visitFeePaise != null && booking.visitChargePaise != null && (
            <Row label={tBookings("detail.visitCharge")} value={money(booking.visitChargePaise)} />
          )}
          {total != null && <Row label={tBookings("detail.total")} value={money(total)} />}
          {booking.offer && (
            <Row
              label={t("offer", { name: booking.offer.nameEn })}
              value={
                booking.offer.discountPaise == null
                  ? t("offerPending")
                  : `−${money(offerDiscountPaise(booking))}`
              }
            />
          )}
          {creditPaise(booking) > 0 && (
            <Row label={tBookings("offer.credit")} value={`−${money(creditPaise(booking))}`} />
          )}
          {total != null && <Row label={t("payable")} value={money(payablePaise(total, booking))} />}
          <Row label={tBookings("payments.paid")} value={money(booking.paidPaise)} />
          {booking.platformFee && (
            <Row
              label={t("platformFee", { rate: String(Number(booking.platformFee.rateBps) / 100) })}
              value={
                <Link
                  href={`/admin/commission/${booking.providerId}`}
                  className="tap-area font-medium text-primary underline"
                >
                  {money(booking.platformFee.amountPaise)}
                  {booking.platformFee.reversed && ` (${t("platformFeeReversed")})`}
                </Link>
              }
            />
          )}
        </Block>

        <Block title={t("payments")}>
          {booking.payments.length === 0 ? (
            <p className="text-muted-foreground">—</p>
          ) : (
            booking.payments.map((p) => (
              <Row
                key={p.id}
                label={`${formatDateTime(p.createdAt, locale)} · ${paymentMethod(p.method)} · ${paymentStatus(p.status)}`}
                value={money(p.amountPaise)}
              />
            ))
          )}
        </Block>
      </div>

      {booking.quotations.length > 0 && (
        <Block title={t("quotations")}>
          {booking.quotations.map((q) => (
            <Row
              key={q.id}
              label={`${formatDateTime(q.createdAt, locale)} · ${quotationKind(q.kind)} · ${quotationStatus(q.status)}`}
              value={money(q.amountPaise)}
            />
          ))}
        </Block>
      )}

      <BookingWorkerSection booking={booking} viewer="admin" />

      {booking.photos.length + booking.updates.reduce((n, u) => n + u.photoIds.length, 0) > 0 && (
        <Card className="flex flex-col gap-3 p-5">
          <h2 className="font-semibold">{t("photos")}</h2>
          <ul className="grid grid-cols-3 gap-2 sm:grid-cols-6">
            {[...booking.photos.map((p) => p.fileId), ...booking.updates.flatMap((u) => u.photoIds)].map(
              (fileId, index) => (
                <li key={fileId}>
                  <a
                    href={adminBookingPhotoUrl(booking.id, fileId)}
                    target="_blank"
                    rel="noopener noreferrer"
                  >
                    {/* eslint-disable-next-line @next/next/no-img-element -- private photo served by the API with the sign-in cookie */}
                    <img
                      src={adminBookingPhotoUrl(booking.id, fileId)}
                      alt={t("photoAlt", { number: index + 1 })}
                      loading="lazy"
                      className="aspect-square w-full rounded-lg border border-border object-cover"
                    />
                  </a>
                </li>
              ),
            )}
          </ul>
        </Card>
      )}

      <Card className="flex flex-col gap-3 p-5">
        <h2 className="font-semibold">{t("history")}</h2>
        <ol className="flex flex-col gap-3 text-sm">
          {view.events.map((event, index) => (
            <li key={index} className="flex flex-col gap-0.5 border-l-2 border-border pl-3">
              <span className="font-medium">
                {event.fromStatus ? `${statusText(event.fromStatus)} → ` : ""}
                {statusText(event.toStatus)}
              </span>
              <span className="text-muted-foreground">
                {t(
                  `actors.${event.actor === "customer" ? "customer" : event.actor === "provider" ? "provider" : "admin"}`,
                  {
                    name: event.actorName ?? "—",
                  },
                )}
                {" · "}
                {formatDateTime(event.createdAt, locale)}
              </span>
              {event.note && <span className="whitespace-pre-line">{event.note}</span>}
            </li>
          ))}
        </ol>
      </Card>

      {OPEN.has(booking.status) && (
        <Card className="flex flex-col gap-3 p-5">
          <h2 className="font-semibold">{t("cancel.title")}</h2>
          <p className="text-sm text-muted-foreground">{t("cancel.help")}</p>
          <AdminCancelBooking bookingId={booking.id} />
        </Card>
      )}
    </div>
  );
}

function Block({ title, children }: { title: string; children: ReactNode }) {
  return (
    <Card className="flex flex-col gap-3 p-5">
      <h2 className="font-semibold">{title}</h2>
      <dl className="flex flex-col gap-2 text-sm">{children}</dl>
    </Card>
  );
}

function Row({ label, value }: { label: string; value: ReactNode }) {
  return (
    <div className="flex justify-between gap-3">
      <dt className="text-muted-foreground">{label}</dt>
      <dd className="text-right">{value}</dd>
    </div>
  );
}
