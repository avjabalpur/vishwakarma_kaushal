import type { components } from "@/services/api/schema";

type Schemas = components["schemas"];
export type MyReferral = Schemas["MyReferral"];
export type ReferralOffer = Schemas["ReferralOffer"];
export type ReferralRule = Schemas["ReferralRule"];
export type AdminReferral = Schemas["AdminReferral"];
export type AdminReferralReward = Schemas["AdminReferralReward"];
export type ReferralSummary = Schemas["ReferralSummary"];
export type AdminOffer = Schemas["AdminOffer"];
export type OfferRequest = Schemas["OfferRequest"];

export type Party = "customer" | "provider";
export type RewardKind = "none" | "booking_credit" | "cash" | "fee_waiver";

/** The invite link: {site}/r/{code}. It remembers the code in this cookie until sign-up. */
export const REFERRAL_PATH = "/r";
export const REFERRAL_COOKIE = "vk_ref";
export const REFERRAL_COOKIE_DAYS = 30;

/** Rewards each side may get (the API checks the same rules). */
export function allowedRewards(party: Party, isReferred: boolean): RewardKind[] {
  if (party === "customer") return ["none", "booking_credit"];
  return isReferred ? ["none", "cash", "fee_waiver"] : ["none", "cash"];
}

export const hasAmount = (kind: string) => kind === "booking_credit" || kind === "cash";

/** A welcome offer the signed-in customer can use now (GET /me/offers). */
export type WelcomeOffer = Schemas["WelcomeOffer"];
