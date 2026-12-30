import {
  ArrowLeft,
  Award,
  CalendarClock,
  CalendarDays,
  Camera,
  ClipboardList,
  KeyRound,
  MapPin,
  Phone,
  ReceiptIndianRupee,
  TriangleAlert,
  UserRound,
  Wallet,
} from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import type { ReactNode } from "react";
import { Badge } from "@/components/ui/badge";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { providerProfilePath } from "@/features/portfolio";
import { ProviderAvatar, providerNames } from "@/features/providers";
import { RatingSummary } from "@/features/reviews";
import { BookingReviews } from "@/features/reviews/server";
import { Link } from "@/i18n/navigation";
import { formatDateTime } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import { bookingPhotoUrl } from "../lib/booking-photos";
import { formatBookingDate, indiaDate } from "../lib/dates";
import { CUSTOMER_BOOKINGS_PATH, PROVIDER_BOOKINGS_PATH } from "../lib/paths";
import { receiptPath } from "../lib/receipt";
import type { BookingDetail, BookingQuotation, BookingViewer } from "../types/booking";
import { MAX_PHOTOS_PER_KIND, toTimeSlot } from "../types/booking";
import {
  AddBookingPhoto,
  CompleteWork,
  CustomerCancel,
  FinishDateForm,
  PaymentAnswer,
  ProposeTimeForm,
  ProviderCancel,
  QuotationAnswer,
  QuotationForm,
  RecordPaymentForm,
  RequestDecision,
  StartWork,
  TimeProposalAnswer,
  WorkUpdateForm,
} from "./booking-actions";
import { BookingStatusBadge, toBookingStatus } from "./booking-status-badge";
import { BookingWorkerSection, StartCodeCard } from "./booking-worker";
import { ListedPrice } from "./listed-price";
import { creditPaise, offerDiscountPaise, payablePaise } from "../lib/offer";
import { BookingPlatformFee } from "./booking-platform-fee";
import { BookingOfferNote } from "./booking-offer-note";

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

const PHOTO_KINDS = ["request", "before", "after"] as const;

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
  const priceAgreed = booking.agreedAmountPaise != null;
  const waitingQuotation = booking.quotations.find((q) => q.status === "submitted");
  // Before a price is agreed the professional sends the main price (not for fixed prices); afterwards, extra work
  // once the work has started.
  const worksOn = status === "confirmed" || status === "in_progress";
  const quotationKind: "main" | "extra" | null = !priceAgreed
    ? worksOn && booking.pricingType !== "fixed"
      ? "main"
      : null
    : status === "in_progress"
      ? "extra"
      : null;
  const overdue = worksOn && booking.expectedFinishDate != null && booking.expectedFinishDate < indiaDate(0);
  // What the customer pays the professional: after completion the total less any welcome-offer discount.
  const expectedTotal =
    status === "completed" && booking.totalPaise != null
      ? payablePaise(Number(booking.totalPaise), booking)
      : priceAgreed
        ? Number(booking.agreedAmountPaise) + expectedVisitCharge(booking)
        : null;
  // What can still be recorded: payments the customer disputed do not count. Unknown until the price is agreed.
  const leftToRecord =
    expectedTotal == null
      ? null
      : expectedTotal -
        booking.payments
          .filter((payment) => payment.status !== "disputed")
          .reduce((sum, payment) => sum + Number(payment.amountPaise), 0);
  const quotationText = {
    title: (kind: "main" | "extra") => t(`quotation.kinds.${kind}`),
    status: (value: "submitted" | "accepted" | "declined") =>
      t(value === "submitted" && isCustomer ? "quotation.waitingForYou" : `quotation.status.${value}`),
    material: t("quotation.material"),
    noMaterial: t("quotation.noMaterial"),
    finishBy: (date: string) => t("progress.finishBy", { date }),
  };
  // The professional's visit charge, copied when booking: with one, the booking can finish with the visit only.
  const hasVisitFee = booking.visitFeePaise != null;
  // A business names a worker and starts with the customer's start code (see BookingWorkerSection).
  const isBusiness = booking.providerAccountType === "business";
  const professional = providerNames({
    accountType: booking.providerAccountType,
    businessName: booking.providerBusinessName,
    displayName: booking.providerName,
  });
  const open = status === "requested" || status === "confirmed" || status === "in_progress";
  // The customer shows the work before it starts; the professional adds photos before and after it.
  const canAddPhoto = (kind: (typeof PHOTO_KINDS)[number]) =>
    booking.photos.filter((p) => p.kind === kind).length < MAX_PHOTOS_PER_KIND &&
    (kind === "request"
      ? isCustomer && (status === "requested" || status === "confirmed")
      : !isCustomer && (kind === "before" ? worksOn : status === "in_progress"));
  const showPhotos = booking.photos.length > 0 || PHOTO_KINDS.some(canAddPhoto);
  const serviceName = locale === "hi" ? booking.serviceNameHi : booking.serviceNameEn;
  const slotLabel = (slot: string | null | undefined) => {
    const known = toTimeSlot(slot);
    return known ? t(`slots.${known}`) : "";
  };
  const preferredSlots = booking.preferredSlots.flatMap((s) => toTimeSlot(s) ?? []);
  const fullSlots = (booking.fullSlots ?? []).flatMap((s) => toTimeSlot(s) ?? []);
  const proposals = booking.timeProposals ?? [];
  const waitingProposal = proposals.find((p) => p.status === "submitted");
  const lastProposal = proposals.at(-1);
  // The customer turned down the professional's suggested time, which ended the request.
  const endedBySuggestion =
    status === "cancelled" && booking.cancelledBy === "customer" && lastProposal?.status === "declined";
  const ongoingJobs = Number(booking.ongoingJobs ?? 0);
  const findAnother =
    isCustomer &&
    (status === "declined" ||
      status === "expired" ||
      (status === "cancelled" && booking.cancelledBy !== "customer") ||
      endedBySuggestion);

  return (
    <div className="flex flex-col gap-5">
      <Link
        href={isCustomer ? CUSTOMER_BOOKINGS_PATH : PROVIDER_BOOKINGS_PATH}
        className="tap-area flex items-center gap-1 self-start text-sm font-medium text-primary underline-offset-4 hover:underline"
      >
        <ArrowLeft className="size-4" aria-hidden="true" />
        {t("detail.back")}
      </Link>

      <div className="flex flex-col gap-2">
        <div className="flex flex-wrap items-center gap-2">
          <h1 className="text-2xl font-bold tracking-tight sm:text-3xl">{serviceName}</h1>
          <BookingStatusBadge status={booking.status} timeSuggestedTo={waitingProposal && viewer} />
        </div>
        <p className="text-sm text-muted-foreground">{t("detail.reference", { code: booking.code })}</p>
      </div>

      <Card className="flex flex-col gap-4 border-primary/30 bg-primary/5 p-5 [--color-muted-foreground:var(--color-muted-strong)]">
        <p>
          {isCustomer && status === "requested" && waitingProposal
            ? t("detail.next.customer.timeSuggested")
            : t(`detail.next.${viewer}.${status}`)}
        </p>
        {status === "requested" && booking.respondBy && (
          <p className="flex items-center gap-2 text-sm font-medium">
            <CalendarClock className="size-4 shrink-0 text-primary" aria-hidden="true" />
            {t(`detail.respondBy.${waitingProposal ? (isCustomer ? "you" : "customer") : "provider"}`, {
              time: formatDateTime(booking.respondBy, locale),
            })}
          </p>
        )}
        {endedBySuggestion ? (
          <p className="text-sm">{t("timeProposal.endedRequest")}</p>
        ) : (
          status === "cancelled" &&
          booking.cancelledBy && (
            <p className="text-sm">
              {t(
                `detail.cancelledBy.${booking.cancelledBy === "provider" ? "provider" : booking.cancelledBy === "admin" ? "admin" : isCustomer ? "you" : "customer"}`,
              )}
            </p>
          )
        )}
        {status === "declined" && <p className="text-sm">{t("detail.declinedText")}</p>}
        {(status === "cancelled" || status === "declined") && booking.reason && !endedBySuggestion && (
          <p className="text-sm text-muted-foreground">{t("detail.reason", { reason: booking.reason })}</p>
        )}
        {findAnother && (
          <Link href={`/services/${booking.serviceSlug}`} className={`${buttonVariants()} self-start`}>
            {t("detail.findAnother")}
          </Link>
        )}

        {waitingProposal && (
          <div className="flex flex-col gap-3 rounded-(--radius-control) border border-accent/60 bg-accent-soft p-4">
            <p className="font-medium">
              {t(isCustomer ? "timeProposal.customerAsk" : "timeProposal.providerWaiting", {
                date: formatBookingDate(waitingProposal.scheduledDate, locale),
                slot: slotLabel(waitingProposal.timeSlot),
              })}
            </p>
            {waitingProposal.note && <p className="text-sm whitespace-pre-line">{waitingProposal.note}</p>}
            {isCustomer && <TimeProposalAnswer bookingId={booking.id} endsRequest={status === "requested"} />}
          </div>
        )}

        {/* actions allowed at this step */}
        {isCustomer && (status === "requested" || status === "confirmed") && (
          <CustomerCancel bookingId={booking.id} />
        )}
        {!isCustomer && ongoingJobs > 0 && (status === "requested" || status === "confirmed") && (
          <p className="flex items-start gap-2 text-sm font-medium">
            <TriangleAlert className="mt-0.5 size-4 shrink-0 text-accent-hover" aria-hidden="true" />
            {t("detail.ongoingJobs", { count: ongoingJobs })}
          </p>
        )}
        {!isCustomer && status === "requested" && (
          <>
            <RequestDecision
              key={fullSlots.join()}
              bookingId={booking.id}
              preferredSlots={preferredSlots}
              fullSlots={fullSlots}
            />
            <ProposeTimeForm
              bookingId={booking.id}
              providerId={booking.providerId}
              defaultDate={booking.scheduledDate}
              openLabel={waitingProposal ? t("timeProposal.change") : t("timeProposal.suggest")}
            />
          </>
        )}
        {!isCustomer && status === "confirmed" && (
          <div className="flex flex-col gap-3 sm:flex-row sm:flex-wrap sm:items-start">
            {!isBusiness && <StartWork bookingId={booking.id} />}
            <ProposeTimeForm
              bookingId={booking.id}
              providerId={booking.providerId}
              defaultDate={booking.scheduledDate}
              openLabel={waitingProposal ? t("timeProposal.change") : t("timeProposal.move")}
            />
            <ProviderCancel bookingId={booking.id} />
          </div>
        )}
        {!isCustomer && status === "in_progress" && (priceAgreed || hasVisitFee) && (
          <CompleteWork
            bookingId={booking.id}
            note={
              !priceAgreed && hasVisitFee
                ? t("actions.completeVisitOnly", { amount: money(booking.visitFeePaise) })
                : undefined
            }
          />
        )}
        {!isCustomer && status === "in_progress" && !priceAgreed && !hasVisitFee && (
          <p className="text-sm text-muted-foreground">{t("actions.priceNeeded")}</p>
        )}
      </Card>

      <BookingWorkerSection booking={booking} viewer={viewer} />

      {isCustomer && booking.startCode && <StartCodeCard code={booking.startCode} />}

      {/* Until the work starts a business booking shows the start code instead, so the two are not mixed up. */}
      {isCustomer && booking.completionCode && !booking.startCode && (
        <Card className="flex flex-col items-start gap-2 border-accent/60 bg-accent-soft p-5">
          <h2 className="flex items-center gap-2 font-semibold">
            <KeyRound className="size-5 text-primary" aria-hidden="true" />
            {t("code.title")}
          </h2>
          <p className="font-mono text-4xl font-bold tracking-[0.3em]">{booking.completionCode}</p>
          <p className="text-sm text-muted-foreground">{t("code.text")}</p>
        </Card>
      )}

      {status === "completed" && booking.reviews && (
        <BookingReviews
          bookingId={booking.id}
          viewer={viewer}
          state={booking.reviews}
          counterpartName={isCustomer ? professional.title : booking.customerName}
        />
      )}

      <Section icon={<ReceiptIndianRupee />} title={t("detail.price")}>
        <ListedPrice
          pricingType={booking.pricingType}
          priceMinPaise={booking.priceMinPaise}
          priceMaxPaise={booking.priceMaxPaise}
          unit={booking.unit}
          visitFeePaise={booking.visitFeePaise}
          visitFeeWaivedAbovePaise={booking.visitFeeWaivedAbovePaise}
          explain={isCustomer && open && !priceAgreed}
        />

        {booking.quotations.map((quotation) => (
          <QuotationCard
            key={quotation.id}
            quotation={quotation}
            money={money}
            locale={locale}
            t={quotationText}
          >
            {isCustomer && quotation.status === "submitted" && status !== "completed" && (
              <QuotationAnswer bookingId={booking.id} />
            )}
          </QuotationCard>
        ))}

        {priceAgreed &&
          status !== "completed" &&
          booking.quotations.some((q) => q.kind === "extra" && q.status === "accepted") && (
            <p className="flex justify-between gap-3 border-t border-border pt-3 font-semibold">
              <span>{t("quotation.agreedTotal")}</span>
              <span>{money(booking.agreedAmountPaise)}</span>
            </p>
          )}

        {!isCustomer && quotationKind && (
          <QuotationForm
            key={`${quotationKind}-${booking.quotations.length}`}
            bookingId={booking.id}
            kind={quotationKind}
            revising={waitingQuotation != null}
            hint={
              quotationKind === "main" && hasVisitFee && booking.visitFeeWaivedAbovePaise != null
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
            {hasVisitFee && (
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
            {offerDiscountPaise(booking) + creditPaise(booking) > 0 && (
              <>
                {offerDiscountPaise(booking) > 0 && (
                  <div className="flex justify-between gap-3">
                    <dt className="text-muted-foreground">{t("offer.discount")}</dt>
                    <dd className="whitespace-nowrap">−{money(offerDiscountPaise(booking))}</dd>
                  </div>
                )}
                {creditPaise(booking) > 0 && (
                  <div className="flex justify-between gap-3">
                    <dt className="text-muted-foreground">{t("offer.credit")}</dt>
                    <dd className="whitespace-nowrap">−{money(creditPaise(booking))}</dd>
                  </div>
                )}
                <div className="flex justify-between gap-3 text-base font-semibold">
                  <dt>{isCustomer ? t("offer.youPay") : t("offer.customerPays")}</dt>
                  <dd>{money(payablePaise(Number(booking.totalPaise), booking))}</dd>
                </div>
                {!isCustomer && <p className="text-muted-foreground">{t("offer.platformPaysBoth")}</p>}
              </>
            )}
          </dl>
        )}
        <BookingOfferNote booking={booking} />
        {!isCustomer && <BookingPlatformFee booking={booking} />}
        {isCustomer && status === "completed" && booking.totalPaise != null && (
          <Link
            href={receiptPath(booking.id)}
            className={`${buttonVariants({ variant: "outline" })} self-start`}
          >
            <ReceiptIndianRupee aria-hidden="true" />
            {t("receipt.open")}
          </Link>
        )}
      </Section>

      <div className="grid gap-5 md:grid-cols-2">
        <Section icon={<CalendarDays />} title={t("detail.when")}>
          {booking.timeSlot ? (
            <p>
              {formatBookingDate(booking.scheduledDate, locale)} · {slotLabel(booking.timeSlot)}
            </p>
          ) : (
            <>
              <p>{formatBookingDate(booking.scheduledDate, locale)}</p>
              <p className="text-sm text-muted-foreground">
                {t(isCustomer ? "detail.preferredSlotsYours" : "detail.preferredSlots", {
                  slots: preferredSlots.map((s) => t(`slots.${s}`)).join(", "),
                })}
              </p>
            </>
          )}
          {booking.expectedFinishDate && (
            <p className="flex flex-wrap items-center gap-2 text-sm">
              {t("progress.finishBy", { date: formatBookingDate(booking.expectedFinishDate, locale) })}
              {overdue && <Badge variant="danger">{t("progress.overdue")}</Badge>}
            </p>
          )}
          {!isCustomer && worksOn && (
            <FinishDateForm bookingId={booking.id} current={booking.expectedFinishDate ?? null} />
          )}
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

      {(worksOn || booking.updates.length > 0) && (
        <Section icon={<ClipboardList />} title={t("progress.title")}>
          {booking.updates.length === 0 && (
            <p className="text-sm text-muted-foreground">
              {isCustomer ? t("progress.emptyCustomer") : t("progress.emptyProvider")}
            </p>
          )}
          <ol className="flex flex-col gap-4">
            {booking.updates.map((update) => (
              <li key={update.id} className="flex flex-col gap-2 border-l-2 border-primary/30 pl-4">
                <span className="text-sm text-muted-foreground">
                  {formatDateTime(update.createdAt, locale)}
                </span>
                {update.kind === "finish_date" && update.newFinishDate && (
                  <span className="font-medium">
                    {t("progress.finishChanged", { date: formatBookingDate(update.newFinishDate, locale) })}
                  </span>
                )}
                <p className="whitespace-pre-line">{update.note}</p>
                {update.nextVisitDate && (
                  <p className="text-sm font-medium">
                    {t("progress.nextVisit", { date: formatBookingDate(update.nextVisitDate, locale) })}
                  </p>
                )}
                {update.photoIds.length > 0 && (
                  <ul className="grid grid-cols-3 gap-2 sm:grid-cols-5">
                    {update.photoIds.map((fileId, index) => (
                      <li key={fileId}>
                        <a
                          href={bookingPhotoUrl(booking.id, fileId)}
                          target="_blank"
                          rel="noopener noreferrer"
                        >
                          {/* eslint-disable-next-line @next/next/no-img-element -- private photo served by the API with the sign-in cookie */}
                          <img
                            src={bookingPhotoUrl(booking.id, fileId)}
                            alt={t("progress.photoAlt", { number: index + 1 })}
                            loading="lazy"
                            className="aspect-square w-full rounded-lg border border-border object-cover"
                          />
                        </a>
                      </li>
                    ))}
                  </ul>
                )}
              </li>
            ))}
          </ol>
          {!isCustomer && worksOn && <WorkUpdateForm bookingId={booking.id} />}
        </Section>
      )}

      {(worksOn || status === "completed") && (
        <Section icon={<Wallet />} title={t("payments.title")}>
          <p className="text-sm text-muted-foreground">{t("payments.intro")}</p>
          <dl className="flex flex-col gap-1 text-sm">
            {expectedTotal != null && (
              <div className="flex justify-between gap-3">
                <dt className="text-muted-foreground">{t("payments.expectedTotal")}</dt>
                <dd>{money(expectedTotal)}</dd>
              </div>
            )}
            <div className="flex justify-between gap-3">
              <dt className="text-muted-foreground">{t("payments.paid")}</dt>
              <dd>{money(booking.paidPaise)}</dd>
            </div>
            {expectedTotal != null && (
              <div className="flex justify-between gap-3 text-base font-semibold">
                <dt>{t("payments.balance")}</dt>
                <dd>{money(Math.max(0, expectedTotal - Number(booking.paidPaise)))}</dd>
              </div>
            )}
          </dl>
          {booking.payments.length === 0 ? (
            <p className="text-sm text-muted-foreground">{t("payments.empty")}</p>
          ) : (
            <ul className="flex flex-col gap-3">
              {booking.payments.map((payment) => (
                <li
                  key={payment.id}
                  className="flex flex-col gap-2 rounded-(--radius-control) border border-border bg-background p-3"
                >
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <span className="font-semibold">
                      {money(payment.amountPaise)} ·{" "}
                      {t(`payments.methods.${paymentMethodKey(payment.method)}`)}
                    </span>
                    <Badge
                      variant={
                        payment.status === "confirmed"
                          ? "success"
                          : payment.status === "disputed"
                            ? "danger"
                            : "accent"
                      }
                    >
                      {t(
                        `payments.${isCustomer ? "statusForCustomer" : "status"}.${paymentStatusKey(payment.status)}`,
                      )}
                    </Badge>
                  </div>
                  <span className="text-sm text-muted-foreground">
                    {[formatDateTime(payment.createdAt, locale), payment.note].filter(Boolean).join(" · ")}
                  </span>
                  {isCustomer && payment.status === "pending" && (
                    <PaymentAnswer bookingId={booking.id} paymentId={payment.id} />
                  )}
                </li>
              ))}
            </ul>
          )}
          {!isCustomer && (leftToRecord == null || leftToRecord >= 100) && (
            <RecordPaymentForm
              bookingId={booking.id}
              leftPaise={leftToRecord}
              leftText={leftToRecord == null ? null : t("payments.left", { amount: money(leftToRecord) })}
            />
          )}
        </Section>
      )}

      <Section icon={<UserRound />} title={isCustomer ? t("detail.professional") : t("detail.customer")}>
        {isCustomer ? (
          <div className="flex items-start gap-3">
            <ProviderAvatar
              providerId={booking.providerId}
              photoId={booking.providerPhotoId}
              name={professional.title}
            />
            <div className="flex flex-col gap-1">
              <p className="font-semibold">{professional.title}</p>
              {professional.owner && (
                <p className="text-sm text-muted-foreground">
                  {t("detail.owner", { name: professional.owner })}
                </p>
              )}
              {professional.businessName && (
                <p className="text-sm text-muted-foreground">{professional.businessName}</p>
              )}
              {booking.providerPmVishwakarma && (
                <Badge variant="accent" className="self-start">
                  <Award className="size-3" aria-hidden="true" />
                  {t("book.pmVishwakarma")}
                </Badge>
              )}
              <Link
                href={providerProfilePath(booking.providerId)}
                className="tap-area self-start text-sm font-medium text-primary underline-offset-4 hover:underline focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
              >
                {t("book.seeProfile")}
              </Link>
              {booking.reviews && (
                <RatingSummary
                  avg={booking.reviews.counterpartRatingAvg}
                  count={booking.reviews.counterpartRatingCount}
                />
              )}
            </div>
          </div>
        ) : (
          <div className="flex flex-col gap-1">
            <p className="font-semibold">{booking.customerName}</p>
            {booking.reviews && (
              <RatingSummary
                avg={booking.reviews.counterpartRatingAvg}
                count={booking.reviews.counterpartRatingCount}
              />
            )}
          </div>
        )}
        <ContactLine
          phone={isCustomer ? booking.providerPhone : booking.customerPhone}
          hiddenText={booking.status === "requested" ? t("detail.phoneHidden") : null}
          callLabel={(phone) => t("detail.call", { phone })}
        />
        {booking.customerNote && (
          <div className="flex flex-col gap-1 border-t border-border pt-3">
            <span className="text-sm text-muted-foreground">
              {t(isCustomer ? "detail.customerNoteYours" : "detail.customerNote")}
            </span>
            <p className="whitespace-pre-line">{booking.customerNote}</p>
          </div>
        )}
      </Section>

      {showPhotos && (
        <Section icon={<Camera />} title={t("detail.photos")}>
          {PHOTO_KINDS.map((kind) => {
            const photos = booking.photos.filter((p) => p.kind === kind);
            const canAdd = canAddPhoto(kind);
            if (photos.length === 0 && !canAdd) return null;
            return (
              <div key={kind} className="flex flex-col gap-2">
                <h3 className="text-sm font-medium text-muted-foreground">
                  {kind === "request" && isCustomer
                    ? t("detail.photosYours")
                    : t(`detail.photoKinds.${kind}`)}
                </h3>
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
        </Section>
      )}

      <Section icon={<CalendarDays />} title={t("detail.timeline")}>
        <ol className="flex flex-col gap-2 text-sm">
          {(
            [
              ["created", booking.createdAt],
              ["confirmed", booking.confirmedAt],
              ["started", booking.startedAt],
              ["completed", booking.completedAt],
              ["declined", booking.declinedAt],
              ["cancelled", booking.cancelledAt],
              ["expired", booking.expiredAt],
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
  /** Why there is no number yet; null once the booking has ended (nothing more will be shared). */
  hiddenText: string | null;
  callLabel: (phone: string) => string;
}) {
  if (!phone) return hiddenText && <p className="text-sm text-muted-foreground">{hiddenText}</p>;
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

type QuotationText = {
  title: (kind: "main" | "extra") => string;
  status: (value: "submitted" | "accepted" | "declined") => string;
  material: string;
  noMaterial: string;
  finishBy: (date: string) => string;
};

/** One price from the professional: the main price of the work, or extra work. */
function QuotationCard({
  quotation,
  money,
  locale,
  t,
  children,
}: {
  quotation: BookingQuotation;
  money: (paise: number | string) => string;
  locale: string;
  t: QuotationText;
  children?: ReactNode;
}) {
  const status =
    quotation.status === "accepted" ? "accepted" : quotation.status === "declined" ? "declined" : "submitted";
  return (
    <div className="flex flex-col gap-2 rounded-(--radius-control) border border-border bg-background p-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <span className="text-sm font-medium">{t.title(quotation.kind === "extra" ? "extra" : "main")}</span>
        <Badge variant={status === "accepted" ? "success" : status === "declined" ? "danger" : "accent"}>
          {t.status(status)}
        </Badge>
      </div>
      <p className="text-2xl font-bold">{money(quotation.amountPaise)}</p>
      <p className="text-sm text-muted-foreground">
        {quotation.includesMaterial ? t.material : t.noMaterial}
      </p>
      {quotation.expectedFinishDate && (
        <p className="text-sm">{t.finishBy(formatBookingDate(quotation.expectedFinishDate, locale))}</p>
      )}
      {quotation.notes && <p className="text-sm whitespace-pre-line">{quotation.notes}</p>}
      {children}
    </div>
  );
}

/** The visit charge the booking will settle with (same rule as the API): the copied charge, unless the agreed work is above the waiver. */
function expectedVisitCharge(booking: BookingDetail): number {
  if (booking.visitFeePaise == null) return 0;
  const waiver = booking.visitFeeWaivedAbovePaise;
  const agreed = booking.agreedAmountPaise;
  if (waiver != null && agreed != null && Number(agreed) > Number(waiver)) return 0;
  return Number(booking.visitFeePaise ?? 0);
}

function paymentMethodKey(method: string): "cash" | "upi" | "bank_transfer" | "other" {
  return method === "cash" || method === "upi" || method === "bank_transfer" ? method : "other";
}

function paymentStatusKey(status: string): "pending" | "confirmed" | "disputed" {
  return status === "confirmed" || status === "disputed" ? status : "pending";
}
