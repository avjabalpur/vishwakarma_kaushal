import { NextResponse, type NextRequest } from "next/server";
import createMiddleware from "next-intl/middleware";
import {
  LOGIN_PATH,
  PROTECTED_PATH_PREFIXES,
  SESSION_UNAVAILABLE_HEADER,
} from "./features/auth/config/routes";
import { routing } from "./i18n/routing";

/**
 * Runs before every page request:
 *  1. Silent token refresh: if the 15-minute access token has expired but a refresh token exists, ask the API
 *     for a new pair and redirect once to the same URL, so the page renders with a valid token. If the API does not
 *     answer, pages are told so: the visitor may still be signed in.
 *  2. Optimistic auth gate: protected pages without any session go to /login?next=... (the API remains the real
 *     security boundary).
 *  3. A professional who is not on the site: the not-found page with a real 404 status. The page itself cannot set it,
 *     because its shell is sent before the profile is read.
 *  4. Locale routing (English at /, Hindi at /hi).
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
  request.headers.delete(SESSION_UNAVAILABLE_HEADER); // only this proxy may set it

  if (
    request.method === "GET" &&
    refreshToken &&
    !isFresh(accessToken) &&
    !request.cookies.has(REFRESH_ATTEMPT_COOKIE)
  ) {
    const setCookies = await refreshSession(refreshToken);
    if (setCookies === "unavailable") {
      request.headers.set(SESSION_UNAVAILABLE_HEADER, "1");
    } else if (setCookies) {
      const response = NextResponse.redirect(request.nextUrl);
      // Go through response.cookies for every cookie: it re-serialises Set-Cookie from its own list, so headers
      // appended by hand would be dropped.
      for (const header of setCookies) {
        const cookie = parseSetCookie(header);
        if (cookie) response.cookies.set(cookie);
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
    loginUrl.searchParams.set("next", pathname + request.nextUrl.search);
    const response = NextResponse.redirect(loginUrl);
    response.cookies.delete(ACCESS_COOKIE);
    return response;
  }

  if (await isUnknownProfessional(request, pathname)) {
    return NextResponse.rewrite(new URL(`/${locale ?? routing.defaultLocale}/not-found`, request.url));
  }

  return handleI18nRouting(request);
}

export const config = {
  // Every page, but not API routes, Next.js internals, or files with an extension (images, favicon, ...).
  matcher: "/((?!api|_next|_vercel|.*\\..*).*)",
};

/**
 * True when the address is a professional's page and the API says there is no such professional. If the API cannot
 * answer, the page decides.
 */
async function isUnknownProfessional(request: NextRequest, pathname: string): Promise<boolean> {
  const id = /^\/professionals\/([^/]+)\/?$/.exec(pathname)?.[1];
  if (!id || request.method !== "GET") return false;
  if (!/^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/i.test(id)) return true;
  try {
    const response = await fetch(`${API_BASE_URL}/api/v1/providers/${id}/profile`, { cache: "no-store" });
    // Read to the end to free the connection. (Cancelling never finishes: Next keeps a second copy of the body.)
    await response.arrayBuffer();
    return response.status === 404;
  } catch {
    return false;
  }
}

/**
 * Calls POST /auth/refresh as the web client; returns the API's Set-Cookie headers, null when the session has ended, or
 * "unavailable" when the API could not answer.
 */
async function refreshSession(refreshToken: string): Promise<string[] | "unavailable" | null> {
  try {
    const response = await fetch(`${API_BASE_URL}/api/v1/auth/refresh`, {
      method: "POST",
      headers: { "X-VK-Client": "web", cookie: `${REFRESH_COOKIE}=${refreshToken}` },
      cache: "no-store",
    });
    if (response.status >= 500 || response.status === 429) return "unavailable";
    return response.ok ? response.headers.getSetCookie() : null;
  } catch {
    return "unavailable";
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

type ParsedCookie = {
  name: string;
  value: string;
  path?: string;
  domain?: string;
  expires?: Date;
  maxAge?: number;
  httpOnly?: boolean;
  secure?: boolean;
  sameSite?: "lax" | "strict" | "none";
};

/** Parses one Set-Cookie header from the API ("name=value; path=/; httponly; ...") into cookie options. */
function parseSetCookie(header: string): ParsedCookie | null {
  const [pair, ...attributes] = header.split(";").map((part) => part.trim());
  const separator = pair.indexOf("=");
  if (separator <= 0) return null;

  const cookie: ParsedCookie = { name: pair.slice(0, separator), value: pair.slice(separator + 1) };
  for (const attribute of attributes) {
    const [rawKey, ...rest] = attribute.split("=");
    const key = rawKey.toLowerCase();
    const value = rest.join("=");
    if (key === "path") cookie.path = value;
    else if (key === "domain") cookie.domain = value;
    else if (key === "expires") cookie.expires = new Date(value);
    else if (key === "max-age") cookie.maxAge = Number(value);
    else if (key === "httponly") cookie.httpOnly = true;
    else if (key === "secure") cookie.secure = true;
    else if (key === "samesite") cookie.sameSite = value.toLowerCase() as ParsedCookie["sameSite"];
  }
  return cookie;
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
