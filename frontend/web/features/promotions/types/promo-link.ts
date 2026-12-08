import type { components } from "@/services/api/schema";

export type AdminPromoLink = components["schemas"]["AdminPromoLink"];
export type PromoLinkDay = components["schemas"]["PromoLinkDay"];
export type PromoLinkRequest = components["schemas"]["PromoLinkRequest"];

/** The path a QR code holds: {site}/q/{code}. */
export const SCAN_PATH = "/q";
