import { useLocale, useTranslations } from "next-intl";
import { formatPaise } from "@/lib/format-money";

/** A reward in words, e.g. "₹100 off a booking", "₹200 cash", "Joining fee waived". */
export function RewardText({ kind, amountPaise }: { kind: string; amountPaise: number }) {
  const t = useTranslations("referrals.reward");
  const locale = useLocale();
  const amount = formatPaise(amountPaise, locale);
  switch (kind) {
    case "booking_credit":
      return <>{t("bookingCredit", { amount })}</>;
    case "cash":
      return <>{t("cash", { amount })}</>;
    case "fee_waiver":
      return <>{t("feeWaiver")}</>;
    default:
      return <>{t("none")}</>;
  }
}
