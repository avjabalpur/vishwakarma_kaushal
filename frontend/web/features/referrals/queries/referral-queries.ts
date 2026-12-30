import "server-only";
import { cookies } from "next/headers";
import { getServerApi } from "@/services/api/server-client";
import type { ListParams } from "@/lib/list-query";
import { normalizeReferralCode } from "../lib/referral-code";
import {
  REFERRAL_COOKIE,
  type AdminOffer,
  type AdminReferral,
  type MyReferral,
  type ReferralRule,
  type ReferralSummary,
  type WelcomeOffer,
} from "../types/referral";

/** The signed-in user's code and rewards; null when signed out or the API is unavailable. */
export async function getMyReferral(): Promise<MyReferral | null> {
  try {
    const { data } = await (await getServerApi()).GET("/api/v1/me/referral");
    return data ?? null;
  } catch {
    return null;
  }
}

/** Welcome offers the signed-in customer can use now; empty when signed out or the API is unavailable. */
export async function getWelcomeOffers(): Promise<WelcomeOffer[]> {
  try {
    const { data } = await (await getServerApi()).GET("/api/v1/me/offers");
    return data ?? [];
  } catch {
    return [];
  }
}

/** A code remembered from an invite link (/r/{code}), for the sign-in form. */
export async function getReferralCodeFromCookie(): Promise<string | null> {
  return normalizeReferralCode((await cookies()).get(REFERRAL_COOKIE)?.value);
}

export async function getReferralRules(): Promise<ReferralRule[] | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/referral-rules");
  return data ?? null;
}

export async function getReferralSummary(): Promise<ReferralSummary | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/referrals/summary");
  return data ?? null;
}

export type ReferralFilters = ListParams & { status?: string; page?: number };

export async function getReferrals(filters: ReferralFilters): Promise<{
  items: AdminReferral[];
  page: number;
  pageSize: number;
  totalCount: number;
} | null> {
  const { data } = await (
    await getServerApi()
  ).GET("/api/v1/admin/referrals", {
    params: {
      query: {
        status: filters.status,
        search: filters.search,
        sort: filters.sort,
        dir: filters.dir,
        page: filters.page,
      },
    },
  });
  return data
    ? {
        items: data.items,
        page: Number(data.page),
        pageSize: Number(data.pageSize),
        totalCount: Number(data.totalCount),
      }
    : null;
}

export async function getAdminOffers(): Promise<AdminOffer[] | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/admin/offers");
  return data ?? null;
}
