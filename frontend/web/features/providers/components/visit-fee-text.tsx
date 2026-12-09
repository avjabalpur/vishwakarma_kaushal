import { useLocale, useTranslations } from "next-intl";
import { formatPaise } from "@/lib/format-money";

/**
 * A professional's visit charge in one line, e.g. "Visit charge ₹200 · free if work over ₹1,000 is booked in the same
 * visit". For admin pages now and the customer's provider cards later.
 */
export function VisitFeeText({
  feePaise,
  waivedAbovePaise,
}: {
  feePaise?: number | string | null;
  waivedAbovePaise?: number | string | null;
}) {
  const t = useTranslations("providers.visitFee");
  const locale = useLocale();
  if (feePaise == null) return <>{t("free")}</>;
  const fee = formatPaise(Number(feePaise), locale);
  return (
    <>
      {waivedAbovePaise == null
        ? t("charge", { fee })
        : t("chargeWaived", { fee, amount: formatPaise(Number(waivedAbovePaise), locale) })}
    </>
  );
}
