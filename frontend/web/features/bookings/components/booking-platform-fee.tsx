import { getLocale, getTranslations } from "next-intl/server";
import { Link } from "@/i18n/navigation";
import { formatDate } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import type { BookingDetail } from "../types/booking";

/** Where a professional sees and pays what they owe the platform (owned by the commission feature). */
const PROVIDER_PAYMENTS_PATH = "/provider/payments";

const percent = (bps: number | string) => String(Number(bps) / 100);

/**
 * The platform fee on a booking, for the professional only: the rule before completion, then the fee charged (with
 * offer and referral credits) once completed. The customer never sees it.
 */
export async function BookingPlatformFee({ booking }: { booking: BookingDetail }) {
  if (!booking.platformFee && !booking.feeRule) return null;
  const [t, locale] = await Promise.all([getTranslations("bookings.platformFee"), getLocale()]);
  const money = (paise: number | string) => formatPaise(Number(paise), locale);

  if (booking.platformFee) {
    const fee = booking.platformFee;
    const credits = [
      ["offerCredit", Number(fee.offerCreditPaise)],
      ["referralCredit", Number(fee.referralCreditPaise)],
    ] as const;
    return (
      <dl className="flex flex-col gap-1 border-t border-border pt-3 text-sm">
        <div className="flex justify-between gap-3">
          <dt className="text-muted-foreground">
            {Number(fee.basePaise) > 0
              ? t("charged", { rate: percent(fee.rateBps), base: money(fee.basePaise) })
              : t("none")}
          </dt>
          <dd className={fee.reversed ? "line-through" : undefined}>{money(fee.amountPaise)}</dd>
        </div>
        {fee.reversed && <p className="text-muted-foreground">{t("reversed")}</p>}
        {credits.map(
          ([key, paise]) =>
            paise > 0 && (
              <div key={key} className="flex justify-between gap-3">
                <dt className="text-muted-foreground">{t(key)}</dt>
                <dd className="text-success-strong">−{money(paise)}</dd>
              </div>
            ),
        )}
        <p className="text-muted-foreground">
          {fee.dueOn &&
            Number(fee.amountPaise) > 0 &&
            !fee.reversed &&
            `${t("dueOn", { date: formatDate(fee.dueOn, locale) })} `}
          <Link href={PROVIDER_PAYMENTS_PATH} className="font-semibold text-primary underline">
            {t("open")}
          </Link>
        </p>
      </dl>
    );
  }

  const rule = booking.feeRule!;
  return (
    <p className="border-t border-border pt-3 text-sm text-muted-foreground">
      {Number(rule.maxPaise) > 0
        ? t("rule", { rate: percent(rule.rateBps), min: money(rule.minPaise), max: money(rule.maxPaise) })
        : t("ruleNoMax", { rate: percent(rule.rateBps), min: money(rule.minPaise) })}
    </p>
  );
}
