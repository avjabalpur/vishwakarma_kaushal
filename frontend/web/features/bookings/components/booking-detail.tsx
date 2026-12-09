import {
  ArrowLeft,
  Award,
  CalendarDays,
  Camera,
  KeyRound,
  MapPin,
  Phone,
  ReceiptIndianRupee,
  UserRound,
} from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import type { ReactNode } from "react";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { ProviderAvatar } from "@/features/providers";
import { Link } from "@/i18n/navigation";
import { formatDateTime } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import { bookingPhotoUrl } from "../lib/booking-photos";
import { formatBookingDate } from "../lib/dates";
import { CUSTOMER_BOOKINGS_PATH, PROVIDER_BOOKINGS_PATH } from "../lib/paths";
import type { BookingDetail, BookingViewer } from "../types/booking";
import { MAX_PHOTOS_PER_KIND } from "../types/booking";
import {
  AddBookingPhoto,
  CompleteWork,
  CustomerCancel,
  ProviderCancel,
  QuotationAnswer,
  QuotationForm,
  RequestDecision,
  StartWork,
} from "./booking-actions";
import { slotKey } from "./booking-list";
import { BookingStatusBadge, toBookingStatus } from "./booking-status-badge";
import { ListedPrice } from "./listed-price";

function Section({ icon, title, children }: { icon: ReactNode; title: string; children: ReactNode }) {
  return (
    <Card className="flex flex-col gap-3 p-5">
      <h2 className="flex items-center gap-2 font-semibold [&_svg]:size-5 [&_svg]:text-primary">
        {icon}
        {title}
      </h2>
      {children}
    </Card>
  );
}

/**
 * One booking for its customer or professional: what happens next, the actions allowed at this step, the price and
 * quotation, when and where, contacts (once accepted), photos and progress.
 */
export async function BookingDetailView({
  booking,
  viewer,
}: {
  booking: BookingDetail;
  viewer: BookingViewer;
}) {
  const [t, locale] = await Promise.all([getTranslations("bookings"), getLocale()]);
  const money = (paise: number | string | null | undefined) => formatPaise(Number(paise ?? 0), locale);
  const status = toBookingStatus(booking.status);
  const isCustomer = viewer === "customer";
  const quotation = booking.quotation;
  const quotationWaiting = quotation?.status === "submitted";
  const quotationAccepted = quotation?.status === "accepted";
  const priceAgreed = booking.agreedAmountPaise != null;
  const isPerVisit = booking.pricingType === "per_visit";
  const open = status === "requested" || status === "confirmed" || status === "in_progress";
  const photoCount = (kind: string) => booking.photos.filter((p) => p.kind === kind).length;
  const serviceName = locale === "hi" ? booking.serviceNameHi : booking.serviceNameEn;

  return (
    <div className="flex flex-col gap-5">
      <Link
        href={isCustomer ? CUSTOMER_BOOKINGS_PATH : PROVIDER_BOOKINGS_PATH}
        className="flex items-center gap-1 self-start text-sm font-medium text-primary underline-offset-4 hover:underline"
      >
        <ArrowLeft className="size-4" aria-hidden="true" />
        {t("detail.back")}
      </Link>

      <div className="flex flex-col gap-2">
        <div className="flex flex-wrap items-center gap-2">
          <h1 className="text-2xl font-bold tracking-tight sm:text-3xl">{serviceName}</h1>
          <BookingStatusBadge status={booking.status} />
        </div>
        <p className="text-sm text-muted-foreground">{t("detail.reference", { code: booking.code })}</p>
      </div>

      <Card className="flex flex-col gap-4 border-primary/30 bg-primary/5 p-5">
        <p>{t(`detail.next.${viewer}.${status}`)}</p>
        {status === "cancelled" && booking.cancelledBy && (
          <p className="text-sm">
            {t(
              `detail.cancelledBy.${booking.cancelledBy === "provider" ? "provider" : booking.cancelledBy === "admin" ? "admin" : "customer"}`,
            )}
          </p>
        )}
        {status === "declined" && <p className="text-sm">{t("detail.declinedText")}</p>}
        {(status === "cancelled" || status === "declined") && booking.reason && (
          <p className="text-sm text-muted-foreground">{t("detail.reason", { reason: booking.reason })}</p>
        )}

        {/* actions allowed at this step */}
        {isCustomer && (status === "requested" || status === "confirmed") && (
          <CustomerCancel bookingId={booking.id} />
        )}
        {!isCustomer && status === "requested" && <RequestDecision bookingId={booking.id} />}
        {!isCustomer && status === "confirmed" && (
          <div className="flex flex-col gap-3 sm:flex-row sm:items-start">
            <StartWork bookingId={booking.id} />
            <ProviderCancel bookingId={booking.id} />
          </div>
        )}
        {!isCustomer && status === "in_progress" && (priceAgreed || isPerVisit) && (
          <CompleteWork
            bookingId={booking.id}
            note={
              !priceAgreed && isPerVisit
                ? t("actions.completeVisitOnly", { amount: money(booking.visitFeePaise) })
                : undefined
            }
          />
        )}
        {!isCustomer && status === "in_progress" && !priceAgreed && !isPerVisit && (
          <p className="text-sm text-muted-foreground">{t("actions.priceNeeded")}</p>
        )}
      </Card>

      {isCustomer && booking.completionCode && (
        <Card className="flex flex-col items-start gap-2 border-accent/60 bg-accent-soft p-5">
          <h2 className="flex items-center gap-2 font-semibold">
            <KeyRound className="size-5 text-primary" aria-hidden="true" />
            {t("code.title")}
          </h2>
          <p className="font-mono text-4xl font-bold tracking-[0.3em]">{booking.completionCode}</p>
          <p className="text-sm text-muted-foreground">{t("code.text")}</p>
        </Card>
      )}

      <Section icon={<ReceiptIndianRupee />} title={t("detail.price")}>
        <ListedPrice
          pricingType={booking.pricingType}
          priceMinPaise={booking.priceMinPaise}
          priceMaxPaise={booking.priceMaxPaise}
          unit={booking.unit}
          visitFeeWaivedAbovePaise={booking.visitFeeWaivedAbovePaise}
          explain={isCustomer && open && !priceAgreed}
        />

        {quotation && (
          <div className="flex flex-col gap-2 rounded-(--radius-control) border border-border bg-background p-4">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <span className="text-sm font-medium">{t("quotation.title")}</span>
              <Badge
                variant={
                  quotationAccepted ? "success" : quotation.status === "declined" ? "danger" : "accent"
                }
              >
                {t(
                  `quotation.status.${quotation.status === "accepted" ? "accepted" : quotation.status === "declined" ? "declined" : "submitted"}`,
                )}
              </Badge>
            </div>
            <p className="text-2xl font-bold">{money(quotation.amountPaise)}</p>
            <p className="text-sm text-muted-foreground">
              {quotation.includesMaterial ? t("quotation.material") : t("quotation.noMaterial")}
            </p>
            {quotation.notes && <p className="text-sm whitespace-pre-line">{quotation.notes}</p>}
            {isCustomer && quotationWaiting && status !== "completed" && (
              <QuotationAnswer bookingId={booking.id} />
            )}
          </div>
        )}

        {!isCustomer &&
          (status === "confirmed" || status === "in_progress") &&
          !quotationAccepted &&
          booking.pricingType !== "fixed" && (
            <QuotationForm
              bookingId={booking.id}
              revising={quotation != null}
              hint={
                isPerVisit && booking.visitFeeWaivedAbovePaise != null
                  ? t("quotation.waiverHint", { amount: money(booking.visitFeeWaivedAbovePaise) })
                  : undefined
              }
            />
          )}

        {status === "completed" && booking.totalPaise != null && (
          <dl className="flex flex-col gap-1 border-t border-border pt-3 text-sm">
            <div className="flex justify-between gap-3">
              <dt className="text-muted-foreground">{t("detail.work")}</dt>
              <dd>{money(booking.agreedAmountPaise)}</dd>
            </div>
            {isPerVisit && (
              <div className="flex justify-between gap-3">
                <dt className="text-muted-foreground">
                  {Number(booking.visitChargePaise) === 0 ? t("detail.visitWaived") : t("detail.visitCharge")}
                </dt>
                <dd>{money(booking.visitChargePaise)}</dd>
              </div>
            )}
            <div className="flex justify-between gap-3 text-base font-semibold">
              <dt>{t("detail.total")}</dt>
              <dd>{money(booking.totalPaise)}</dd>
            </div>
          </dl>
        )}
        {(status === "completed" || (open && status !== "requested")) && (
          <p className="text-sm text-muted-foreground">{t("detail.payDirect")}</p>
        )}
      </Section>

      <div className="grid gap-5 md:grid-cols-2">
        <Section icon={<CalendarDays />} title={t("detail.when")}>
          <p>
            {formatBookingDate(booking.scheduledDate, locale)} · {t(`slots.${slotKey(booking.timeSlot)}`)}
          </p>
        </Section>

        <Section icon={<MapPin />} title={t("detail.where")}>
          {booking.addressLine ? (
            <p>
              {[booking.addressLine, booking.locality, booking.city, booking.pincode]
                .filter(Boolean)
                .join(", ")}
            </p>
          ) : (
            <>
              <p>{[booking.locality, booking.city].filter(Boolean).join(", ")}</p>
              <p className="text-sm text-muted-foreground">{t("detail.addressHidden")}</p>
            </>
          )}
        </Section>
      </div>

      <Section icon={<UserRound />} title={isCustomer ? t("detail.professional") : t("detail.customer")}>
        {isCustomer ? (
          <div className="flex items-start gap-3">
            <ProviderAvatar
              providerId={booking.providerId}
              photoId={booking.providerPhotoId}
              name={booking.providerName ?? ""}
            />
            <div className="flex flex-col gap-1">
              <p className="font-semibold">{booking.providerName}</p>
              {booking.providerBusinessName && (
                <p className="text-sm text-muted-foreground">{booking.providerBusinessName}</p>
              )}
              {booking.providerPmVishwakarma && (
                <Badge variant="accent" className="self-start">
                  <Award className="size-3" aria-hidden="true" />
                  {t("book.pmVishwakarma")}
                </Badge>
              )}
            </div>
          </div>
        ) : (
          <p className="font-semibold">{booking.customerName}</p>
        )}
        <ContactLine
          phone={isCustomer ? booking.providerPhone : booking.customerPhone}
          hiddenText={t("detail.phoneHidden")}
          callLabel={(phone) => t("detail.call", { phone })}
        />
        {booking.customerNote && (
          <div className="flex flex-col gap-1 border-t border-border pt-3">
            <span className="text-sm text-muted-foreground">{t("detail.customerNote")}</span>
            <p className="whitespace-pre-line">{booking.customerNote}</p>
          </div>
        )}
      </Section>

      <Section icon={<Camera />} title={t("detail.photos")}>
        {(["request", "before", "after"] as const).map((kind) => {
          const photos = booking.photos.filter((p) => p.kind === kind);
          const canAdd =
            photoCount(kind) < MAX_PHOTOS_PER_KIND &&
            (kind === "request"
              ? isCustomer && (status === "requested" || status === "confirmed")
              : !isCustomer &&
                (kind === "before"
                  ? status === "confirmed" || status === "in_progress"
                  : status === "in_progress"));
          if (photos.length === 0 && !canAdd) return null;
          return (
            <div key={kind} className="flex flex-col gap-2">
              <h3 className="text-sm font-medium text-muted-foreground">{t(`detail.photoKinds.${kind}`)}</h3>
              {photos.length > 0 && (
                <ul className="grid grid-cols-3 gap-2 sm:grid-cols-5">
                  {photos.map((photo, index) => (
                    <li key={photo.fileId}>
                      <a
                        href={bookingPhotoUrl(booking.id, photo.fileId)}
                        target="_blank"
                        rel="noopener noreferrer"
                      >
                        {/* eslint-disable-next-line @next/next/no-img-element -- private photo served by the API with the sign-in cookie */}
                        <img
                          src={bookingPhotoUrl(booking.id, photo.fileId)}
                          alt={t("detail.photoAlt", { number: index + 1 })}
                          loading="lazy"
                          className="aspect-square w-full rounded-lg border border-border object-cover"
                        />
                      </a>
                    </li>
                  ))}
                </ul>
              )}
              {canAdd && (
                <AddBookingPhoto
                  bookingId={booking.id}
                  kind={kind === "request" ? undefined : kind}
                  label={
                    kind === "request"
                      ? t("actions.addPhoto")
                      : kind === "before"
                        ? t("actions.addBefore")
                        : t("actions.addAfter")
                  }
                />
              )}
            </div>
          );
        })}
        {booking.photos.length === 0 && !open && <p className="text-sm text-muted-foreground">—</p>}
      </Section>

      <Section icon={<CalendarDays />} title={t("detail.timeline")}>
        <ol className="flex flex-col gap-2 text-sm">
          {(
            [
              ["created", booking.createdAt],
              ["confirmed", booking.confirmedAt],
              ["started", booking.startedAt],
              ["completed", booking.completedAt],
            ] as const
          )
            .filter(([, at]) => at)
            .map(([key, at]) => (
              <li key={key} className="flex justify-between gap-3">
                <span>{t(`detail.events.${key}`)}</span>
                <span className="text-muted-foreground">{formatDateTime(at, locale)}</span>
              </li>
            ))}
        </ol>
      </Section>
    </div>
  );
}

function ContactLine({
  phone,
  hiddenText,
  callLabel,
}: {
  phone?: string | null;
  hiddenText: string;
  callLabel: (phone: string) => string;
}) {
  if (!phone) return <p className="text-sm text-muted-foreground">{hiddenText}</p>;
  return (
    <a
      href={`tel:${phone}`}
      className="inline-flex h-11 items-center gap-2 self-start rounded-(--radius-control) border border-border bg-surface px-4 text-sm font-medium hover:bg-background"
    >
      <Phone className="size-4 text-primary" aria-hidden="true" />
      {callLabel(formatIndianPhone(phone))}
    </a>
  );
}
