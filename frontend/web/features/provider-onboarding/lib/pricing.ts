export const PRICING_TYPES = [
  "per_visit",
  "per_hour",
  "per_day",
  "fixed",
  "per_unit",
  "starting_from",
  "on_inspection",
] as const;

export type PricingType = (typeof PRICING_TYPES)[number];
