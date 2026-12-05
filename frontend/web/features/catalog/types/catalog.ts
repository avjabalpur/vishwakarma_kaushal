import type { components } from "@/services/api/schema";

export type CategoryItem = components["schemas"]["CategoryItem"];
export type RegionItem = components["schemas"]["RegionItem"];

/** A trade with its services, as shown in pickers. */
export type TradeWithServices = CategoryItem & { services: CategoryItem[] };
