import type { MetadataRoute } from "next";
import { publicEnv } from "@/config/env";
import { getCategories } from "@/features/catalog/server";
import { PRIVACY_PATH, TERMS_PATH } from "@/features/legal";
import { languageAlternates } from "@/lib/page-metadata";
import { routing } from "@/i18n/routing";

/** Every public page that does not belong to one professional, in both languages. */
export default async function sitemap(): Promise<MetadataRoute.Sitemap> {
  const services = (await getCategories()).map((c) => `/services/${c.slug}`);
  const absolute = (path: string) => new URL(path, publicEnv.NEXT_PUBLIC_SITE_URL).href;
  return ["/", "/services", ...services, PRIVACY_PATH, TERMS_PATH].flatMap((path) => {
    const languages = languageAlternates(path);
    return routing.locales.map((locale) => ({
      url: absolute(languages[locale]),
      alternates: {
        languages: Object.fromEntries(Object.entries(languages).map(([key, url]) => [key, absolute(url)])),
      },
    }));
  });
}
