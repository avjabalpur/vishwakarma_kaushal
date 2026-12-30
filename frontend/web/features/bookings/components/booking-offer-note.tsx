import { Gift } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { formatPaise } from "@/lib/format-money";
import type { BookingDetail } from "../types/booking";

/**
 * The welcome offer kept on a booking: its name and terms, and that the discount is worked out on the final amount at
 * completion and paid by the platform. Renders nothing when the booking has no offer.
 */
export async function BookingOfferNote({ booking }: { booking: BookingDetail }) {
  const offer = booking.offer;
  if (!offer) return null;
  const [t, locale] = await Promise.all([getTranslations("bookings.offer"), getLocale()]);
  const money = (paise: number | string | null | undefined) => formatPaise(Number(paise ?? 0), locale);
  const terms =
    offer.discountKind === "percent"
      ? offer.maxDiscountPaise != null
        ? t("percentMax", { percent: Number(offer.percentOff), max: money(offer.maxDiscountPaise) })
        : t("percent", { percent: Number(offer.percentOff) })
      : t("flat", { amount: money(offer.flatOffPaise) });
  const name = (locale === "hi" ? offer.nameHi : null) ?? offer.nameEn;
  const discount = offer.discountPaise == null ? null : Number(offer.discountPaise);

  return (
    <div className="flex items-start gap-3 rounded-(--radius-control) border border-accent/40 bg-accent-soft/50 p-3 text-sm">
      <Gift className="mt-0.5 size-4 shrink-0 text-accent-hover" aria-hidden="true" />
      <div className="flex flex-col gap-0.5">
        <p className="font-semibold">{t("title", { name })}</p>
        <p>
          {terms}
          {Number(offer.minBookingPaise) > 0 && ` · ${t("min", { amount: money(offer.minBookingPaise) })}`}
        </p>
        <p className="text-muted-foreground">
          {discount == null
            ? t("pending")
            : discount > 0
              ? t("applied", { amount: money(discount) })
              : t("notApplied")}
        </p>
      </div>
    </div>
  );
}
