import { NextResponse } from "next/server";
import { normalizeReferralCode } from "./referral-code";
import { REFERRAL_COOKIE, REFERRAL_COOKIE_DAYS } from "../types/referral";

/**
 * An invite link (/r/{code}): remembers the code for 30 days and opens the homepage. The code is checked when the
 * new account is created, so an unknown code only means no referral; nothing else is stored.
 */
export function referralRedirect({
  origin,
  locale,
  defaultLocale,
  code,
}: {
  origin: string;
  locale: string;
  defaultLocale: string;
  code: string;
}): NextResponse {
  const home = new URL(locale === defaultLocale ? "/" : `/${locale}`, origin);
  const response = NextResponse.redirect(home, { status: 302, headers: { "Cache-Control": "no-store" } });
  const normalized = normalizeReferralCode(code);
  if (normalized) {
    response.cookies.set(REFERRAL_COOKIE, normalized, {
      maxAge: REFERRAL_COOKIE_DAYS * 24 * 60 * 60,
      httpOnly: true,
      sameSite: "lax",
      secure: origin.startsWith("https:"),
      path: "/",
    });
  }
  return response;
}
