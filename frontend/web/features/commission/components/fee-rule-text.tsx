import { getLocale, getTranslations } from "next-intl/server";
import { formatPaise } from "@/lib/format-money";
import { ratePercent, type CommissionRule } from "../types/commission";

/** The platform fee rule in one sentence: rate of the work amount, minimum, maximum, when it is due. */
export async function FeeRuleText({ rule, className }: { rule: CommissionRule; className?: string }) {
  const [t, locale] = await Promise.all([getTranslations("commission"), getLocale()]);
  const money = (paise: number | string) => formatPaise(Number(paise), locale);
  const max = Number(rule.maxPaise);
  return (
    <p className={className}>
      {max > 0
        ? t("rule.text", {
            rate: ratePercent(rule.rateBps),
            min: money(rule.minPaise),
            max: money(max),
            days: Number(rule.dueDays),
          })
        : t("rule.textNoMax", {
            rate: ratePercent(rule.rateBps),
            min: money(rule.minPaise),
            days: Number(rule.dueDays),
          })}
    </p>
  );
}
