import { NextResponse, type NextRequest } from "next/server";
import createMiddleware from "next-intl/middleware";
import { LOGIN_PATH, PROTECTED_PATH_PREFIXES } from "./features/auth/config/routes";
import { routing } from "./i18n/routing";

/**
 * Runs before every page request:
 *  1. Silent token refresh: if the 15-minute access token has expired but a refresh token exists, ask the API
 *     for a new pair and redirect once to the same URL, so the page renders with a valid token.
 *  2. Optimistic auth gate: protected pages without any session go to /login?next=... (the API remains the real
 *     security boundary).
 *  3. Locale routing (English at /, Hindi at /hi).
 */
const handleI18nRouting = createMiddleware(routing);

const API_BASE_URL = process.env.API_BASE_URL ?? "http://localhost:5193";
const ACCESS_COOKIE = process.env.ACCESS_COOKIE_NAME ?? "vk_at";
const REFRESH_COOKIE = process.env.REFRESH_COOKIE_NAME ?? "vk_rt";
/** Short-lived marker that prevents a refresh → redirect loop if the browser did not store the new cookies. */
const REFRESH_ATTEMPT_COOKIE = "vk_refresh_attempt";
const EXPIRY_MARGIN_SECONDS = 30;

export default async function proxy(request: NextRequest) {
  const { pathname, locale } = splitLocale(request.nextUrl.pathname);
  const accessToken = request.cookies.get(ACCESS_COOKIE)?.value;
  const refreshToken = request.cookies.get(REFRESH_COOKIE)?.value;

  if (
    request.method === "GET" &&
    refreshToken &&
    !isFresh(accessToken) &&
    !request.cookies.has(REFRESH_ATTEMPT_COOKIE)
  ) {
    const setCookies = await refreshSession(refreshToken);
    if (setCookies) {
      const response = NextResponse.redirect(request.nextUrl);
      for (const cookie of setCookies) {
        response.headers.append("set-cookie", cookie);
      }
      response.cookies.set(REFRESH_ATTEMPT_COOKIE, "1", {
        maxAge: 10,
        httpOnly: true,
        sameSite: "lax",
        path: "/",
      });
      return response;
    }
  }

  const hasSession = Boolean(refreshToken) || isFresh(accessToken);
  if (!hasSession && isProtected(pathname)) {
    const loginUrl = new URL(`${locale ? `/${locale}` : ""}${LOGIN_PATH}`, request.url);
    loginUrl.searchParams.set("next", pathname);
    const response = NextResponse.redirect(loginUrl);
    response.cookies.delete(ACCESS_COOKIE);
    return response;
  }

  return handleI18nRouting(request);
}

export const config = {
  // Every page, but not API routes, Next.js internals, or files with an extension (images, favicon, ...).
  matcher: "/((?!api|_next|_vercel|.*\\..*).*)",
};

/** Calls POST /auth/refresh as the web client; returns the API's Set-Cookie headers, or null on failure. */
async function refreshSession(refreshToken: string): Promise<string[] | null> {
  try {
    const response = await fetch(`${API_BASE_URL}/api/v1/auth/refresh`, {
      method: "POST",
      headers: { "X-VK-Client": "web", cookie: `${REFRESH_COOKIE}=${refreshToken}` },
      cache: "no-store",
    });
    return response.ok ? response.headers.getSetCookie() : null;
  } catch {
    return null;
  }
}

/** True when the JWT exists and expires more than a few seconds from now. Signature is checked by the API. */
function isFresh(token: string | undefined): boolean {
  if (!token) return false;
  try {
    const payload = JSON.parse(atob(token.split(".")[1].replace(/-/g, "+").replace(/_/g, "/"))) as {
      exp?: number;
    };
    return typeof payload.exp === "number" && payload.exp - EXPIRY_MARGIN_SECONDS > Date.now() / 1000;
  } catch {
    return false;
  }
}

function isProtected(pathname: string): boolean {
  return PROTECTED_PATH_PREFIXES.some((prefix) => pathname === prefix || pathname.startsWith(`${prefix}/`));
}

/** "/hi/account" → { locale: "hi", pathname: "/account" }; "/account" → { locale: undefined, pathname: "/account" }. */
function splitLocale(path: string): { locale: string | undefined; pathname: string } {
  const [, first, ...rest] = path.split("/");
  if (first && first !== routing.defaultLocale && (routing.locales as readonly string[]).includes(first)) {
    return { locale: first, pathname: `/${rest.join("/")}` };
  }
  return { locale: undefined, pathname: path };
}
