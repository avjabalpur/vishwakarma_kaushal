import { useLocale, useTranslations } from "next-intl";
import { formatPaise } from "@/lib/format-money";
import { VisitCharge } from "./visit-charge";

// "per_visit" is left out: old bookings priced that way show "Price after inspection" plus their visit charge.
const PRICED = ["per_hour", "per_day", "fixed", "per_unit", "starting_from"] as const;

type ListedPriceProps = {
  pricingType: string;
  priceMinPaise?: number | string | null;
  priceMaxPaise?: number | string | null;
  unit?: string | null;
  /** The professional's visit charge (copied onto a booking); null: free visit. */
  visitFeePaise?: number | string | null;
  visitFeeWaivedAbovePaise?: number | string | null;
  /** Also explain how the final price is set. */
  explain?: boolean;
};

/** The professional's listed price for the service, their visit charge, and (optionally) how the price is agreed. */
export function ListedPrice({
  pricingType,
  priceMinPaise,
  priceMaxPaise,
  unit,
  visitFeePaise,
  visitFeeWaivedAbovePaise,
  explain = false,
}: ListedPriceProps) {
  const t = useTranslations("bookings.price");
  const locale = useLocale();
  const money = (paise: number | string) => formatPaise(Number(paise), locale);
  const known = (PRICED as readonly string[]).includes(pricingType)
    ? (pricingType as (typeof PRICED)[number])
    : null;
  const price =
    priceMinPaise == null
      ? null
      : priceMaxPaise == null
        ? money(priceMinPaise)
        : `${money(priceMinPaise)} – ${money(priceMaxPaise)}`;

  return (
    <div className="flex flex-col gap-2 text-sm">
      <span className="font-semibold text-foreground">
        {known && price ? t(known, { price, unit: unit ?? "" }) : t("on_inspection")}
      </span>
      <VisitCharge
        visitFeePaise={visitFeePaise}
        visitFeeWaivedAbovePaise={visitFeeWaivedAbovePaise}
        explain={explain}
      />
      {explain && (
        <span className="text-muted-foreground">
          {pricingType === "fixed" ? t("howFixed") : t("howQuote")}
        </span>
      )}
    </div>
  );
}
