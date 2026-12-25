/** How a service can be priced. The visit charge is the professional's own (see VisitFeeForm), not a service price. */
export const PRICING_TYPES = [
  "fixed",
  "per_hour",
  "per_day",
  "per_unit",
  "starting_from",
  "on_inspection",
] as const;

export type PricingType = (typeof PRICING_TYPES)[number];
