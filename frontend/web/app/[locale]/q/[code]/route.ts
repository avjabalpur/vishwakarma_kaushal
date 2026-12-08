import { NextResponse, type NextRequest } from "next/server";
import { scanRedirectUrl } from "@/features/promotions/server";
import { routing } from "@/i18n/routing";
import { publicApi } from "@/services/api/public-client";

/**
 * A scanned promotion QR code (/q/{code}): asks the API where the code points now (which also counts the scan) and
 * redirects there. Unknown, paused or ended codes open the homepage. Temporary redirect and no caching, so a changed
 * target applies to the next scan.
 */
export async function GET(request: NextRequest, { params }: RouteContext<"/[locale]/q/[code]">) {
  const { locale, code } = await params;
  let targetPath: string | null = null;
  try {
    const { data } = await publicApi.POST("/api/v1/promo-links/{code}/scan", { params: { path: { code } } });
    targetPath = data?.targetPath ?? null;
  } catch {
    targetPath = null; // API unreachable: still send the visitor somewhere useful
  }

  const url = scanRedirectUrl({
    origin: request.nextUrl.origin,
    locale,
    defaultLocale: routing.defaultLocale,
    code,
    targetPath,
  });
  return NextResponse.redirect(url, { status: 302, headers: { "Cache-Control": "no-store" } });
}
