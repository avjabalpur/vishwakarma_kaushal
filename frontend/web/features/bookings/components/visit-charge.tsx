import { useLocale, useTranslations } from "next-intl";
import { formatPaise } from "@/lib/format-money";

type VisitChargeProps = {
  visitFeePaise?: number | string | null;
  visitFeeWaivedAbovePaise?: number | string | null;
  /** Also tell the customer they pay the visit charge alone when they book no work. */
  explain?: boolean;
};

/**
 * The professional's visit charge, the same for every service: "Free visit", or the charge and the work amount above
 * which it is not charged when the work is booked in the same visit.
 */
export function VisitCharge({ visitFeePaise, visitFeeWaivedAbovePaise, explain = false }: VisitChargeProps) {
  const t = useTranslations("bookings.visit");
  const locale = useLocale();
  if (visitFeePaise == null) return <span className="text-sm text-success-strong">{t("free")}</span>;
  const money = (paise: number | string) => formatPaise(Number(paise), locale);
  return (
    <span className="flex flex-col gap-0.5 text-sm">
      <span className="font-medium text-foreground">{t("charge", { amount: money(visitFeePaise) })}</span>
      {visitFeeWaivedAbovePaise != null && (
        <span className="text-success-strong">
          {t("waived", { amount: money(visitFeeWaivedAbovePaise) })}
        </span>
      )}
      {explain && <span className="text-muted-foreground">{t("onlyVisit")}</span>}
    </span>
  );
}
