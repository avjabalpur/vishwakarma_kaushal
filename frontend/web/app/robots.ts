import type { MetadataRoute } from "next";
import { publicEnv } from "@/config/env";
import { routing } from "@/i18n/routing";

/** Signed-in areas, sign-in, and the short invite (/r) and promotion (/q) links. */
const PRIVATE_PATHS = ["/account", "/admin", "/customer", "/login", "/provider", "/q/", "/r/"];

/** Search engines may read the public pages only. This is not access control: the API protects private data. */
export default function robots(): MetadataRoute.Robots {
  const prefixes = routing.locales.map((locale) => (locale === routing.defaultLocale ? "" : `/${locale}`));
  return {
    rules: {
      userAgent: "*",
      allow: "/",
      disallow: prefixes.flatMap((prefix) => PRIVATE_PATHS.map((path) => prefix + path)),
    },
    sitemap: new URL("/sitemap.xml", publicEnv.NEXT_PUBLIC_SITE_URL).href,
  };
}
