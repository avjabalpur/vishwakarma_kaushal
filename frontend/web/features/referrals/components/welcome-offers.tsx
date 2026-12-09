import { Gift } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { Card } from "@/components/ui/card";
import { formatDate } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { getWelcomeOffers } from "../queries/referral-queries";

/** The welcome offers the signed-in customer can use now. Renders nothing when there are none. */
export async function WelcomeOffers() {
  const [offers, t, locale] = await Promise.all([
    getWelcomeOffers(),
    getTranslations("referrals.welcomeOffers"),
    getLocale(),
  ]);
  if (offers.length === 0) return null;
  const money = (paise: number | string | null | undefined) => formatPaise(Number(paise ?? 0), locale);

  return (
    <Card className="flex flex-col gap-4 p-5 sm:p-6">
      <div className="flex items-start gap-3">
        <span className="flex size-10 shrink-0 items-center justify-center rounded-full bg-accent-soft text-accent-hover">
          <Gift className="size-5" aria-hidden="true" />
        </span>
        <div>
          <h2 className="text-lg font-bold">{t("title")}</h2>
          <p className="text-sm text-muted-foreground">{t("help")}</p>
        </div>
      </div>
      <ul className="flex flex-col gap-3">
        {offers.map((offer) => {
          const discount =
            offer.discountKind === "percent"
              ? offer.maxDiscountPaise
                ? t("percentMax", { percent: Number(offer.percentOff), max: money(offer.maxDiscountPaise) })
                : t("percent", { percent: Number(offer.percentOff) })
              : t("flat", { amount: money(offer.flatOffPaise) });
          const service = (locale === "hi" ? offer.categoryNameHi : offer.categoryNameEn) ?? t("allServices");
          const details = [
            t("first", { count: Number(offer.firstBookings) }),
            service,
            Number(offer.minBookingPaise) > 0 ? t("min", { amount: money(offer.minBookingPaise) }) : null,
            offer.validUntil ? t("until", { date: formatDate(offer.validUntil, locale) }) : null,
          ].filter(Boolean);
          return (
            <li key={offer.id} className="rounded-lg border border-accent/40 bg-accent-soft/50 p-4">
              <p className="text-lg font-bold">{discount}</p>
              <p className="font-medium">{(locale === "hi" ? offer.nameHi : null) ?? offer.nameEn}</p>
              <p className="text-sm text-muted-foreground">{details.join(" · ")}</p>
            </li>
          );
        })}
      </ul>
    </Card>
  );
}
