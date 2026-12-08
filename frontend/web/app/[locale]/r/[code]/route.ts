import type { NextRequest } from "next/server";
import { referralRedirect } from "@/features/referrals/server";
import { routing } from "@/i18n/routing";

/** An invite link: remembers the referral code and opens the homepage. */
export async function GET(request: NextRequest, { params }: RouteContext<"/[locale]/r/[code]">) {
  const { locale, code } = await params;
  return referralRedirect({
    origin: request.nextUrl.origin,
    locale,
    defaultLocale: routing.defaultLocale,
    code,
  });
}
