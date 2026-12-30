import "server-only";
import { getTranslations } from "next-intl/server";
import type { SortOption } from "./list-query";

type SortLabel =
  | "newest"
  | "oldest"
  | "nameAsc"
  | "nameDesc"
  | "lastLogin"
  | "approvedRecent"
  | "cityAsc"
  | "scheduleSoonest"
  | "scheduleLatest"
  | "totalHigh"
  | "totalLow"
  | "codeAsc"
  | "actionAsc"
  | "decidedRecent"
  | "submittedOldest"
  | "submittedNewest"
  | "resolvedRecent"
  | "repliedRecent"
  | "ratingHigh"
  | "ratingLow"
  | "qualifiedRecent"
  | "priceLow"
  | "nearest"
  | "experienceMost"
  | "jobsMost"
  | "amountHigh"
  | "amountLow"
  | "balanceHigh"
  | "blockedRecent";

/**
 * Each list's "Sort by" choices (`field:dir`); the fields match the API's ListSorts. Lists whose own order has a clear name
 * (shown as the menu's first choice) leave that order out.
 */
const SORTS = {
  users: [
    ["createdAt:desc", "newest"],
    ["createdAt:asc", "oldest"],
    ["name:asc", "nameAsc"],
    ["name:desc", "nameDesc"],
    ["lastLogin:desc", "lastLogin"],
  ],
  providers: [
    ["createdAt:desc", "newest"],
    ["createdAt:asc", "oldest"],
    ["name:asc", "nameAsc"],
    ["name:desc", "nameDesc"],
    ["approvedAt:desc", "approvedRecent"],
    ["city:asc", "cityAsc"],
  ],
  bookings: [
    ["scheduled:asc", "scheduleSoonest"],
    ["scheduled:desc", "scheduleLatest"],
    ["createdAt:desc", "newest"],
    ["createdAt:asc", "oldest"],
    ["total:desc", "totalHigh"],
    ["total:asc", "totalLow"],
    ["code:asc", "codeAsc"],
  ],
  audit: [
    ["occurredAt:desc", "newest"],
    ["occurredAt:asc", "oldest"],
    ["action:asc", "actionAsc"],
  ],
  requests: [
    ["createdAt:asc", "oldest"],
    ["createdAt:desc", "newest"],
    ["decidedAt:desc", "decidedRecent"],
    ["name:asc", "nameAsc"],
  ],
  applications: [
    ["submittedAt:asc", "submittedOldest"],
    ["submittedAt:desc", "submittedNewest"],
    ["name:asc", "nameAsc"],
  ],
  complaints: [
    ["createdAt:desc", "newest"],
    ["createdAt:asc", "oldest"],
    ["resolvedAt:desc", "resolvedRecent"],
    ["code:asc", "codeAsc"],
  ],
  feedback: [
    ["createdAt:desc", "newest"],
    ["createdAt:asc", "oldest"],
    ["repliedAt:desc", "repliedRecent"],
  ],
  reviews: [
    ["createdAt:desc", "newest"],
    ["createdAt:asc", "oldest"],
    ["rating:desc", "ratingHigh"],
    ["rating:asc", "ratingLow"],
  ],
  referrals: [
    ["createdAt:desc", "newest"],
    ["createdAt:asc", "oldest"],
    ["qualifiedAt:desc", "qualifiedRecent"],
  ],
  // Own bookings: open ones are soonest first, past ones newest first.
  myBookingsOpen: [
    ["scheduled:desc", "scheduleLatest"],
    ["createdAt:desc", "newest"],
    ["createdAt:asc", "oldest"],
    ["total:desc", "totalHigh"],
    ["total:asc", "totalLow"],
    ["code:asc", "codeAsc"],
  ],
  myBookingsPast: [
    ["createdAt:asc", "oldest"],
    ["scheduled:desc", "scheduleLatest"],
    ["scheduled:asc", "scheduleSoonest"],
    ["total:desc", "totalHigh"],
    ["total:asc", "totalLow"],
    ["code:asc", "codeAsc"],
  ],
  // Newest first by default.
  myFeedback: [
    ["createdAt:asc", "oldest"],
    ["repliedAt:desc", "repliedRecent"],
  ],
  // Recommended by default (PM Vishwakarma first, then rating and distance).
  providerResults: [
    ["rating:desc", "ratingHigh"],
    ["price:asc", "priceLow"],
    ["distance:asc", "nearest"],
    ["experience:desc", "experienceMost"],
    ["jobs:desc", "jobsMost"],
  ],
  // Newest first by default.
  publicReviews: [
    ["createdAt:asc", "oldest"],
    ["rating:desc", "ratingHigh"],
    ["rating:asc", "ratingLow"],
  ],
  // Newest first by default.
  ledger: [
    ["createdAt:asc", "oldest"],
    ["amount:desc", "amountHigh"],
    ["amount:asc", "amountLow"],
  ],
  // Most overdue first by default.
  commissionBalances: [
    ["balance:desc", "balanceHigh"],
    ["name:asc", "nameAsc"],
    ["blockedAt:desc", "blockedRecent"],
  ],
} satisfies Record<string, [string, SortLabel][]>;

/** The translated sort choices of a list. */
export async function getSortOptions(list: keyof typeof SORTS): Promise<SortOption[]> {
  const t = await getTranslations("common.sort");
  return SORTS[list].map(([value, label]) => ({ value, label: t(label) }));
}
