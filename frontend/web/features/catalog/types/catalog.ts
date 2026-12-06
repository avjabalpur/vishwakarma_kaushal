import type { components } from "@/services/api/schema";

export type CategoryItem = components["schemas"]["CategoryItem"];
export type RegionItem = components["schemas"]["RegionItem"];

/** A trade with its services, as shown in pickers. */
export type TradeWithServices = CategoryItem & { services: CategoryItem[] };

/** Who a city list is for: professionals registering (onboarding or live cities) or customers (live only). */
export type RegionAudience = "providers" | "customers";

/** Cache tag for categories and regions; cleared when an admin changes either. */
export const CATALOG_TAG = "catalog";
