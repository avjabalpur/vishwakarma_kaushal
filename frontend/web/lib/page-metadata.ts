import type { Metadata } from "next";
import { site } from "@/config/site";
import { getPathname } from "@/i18n/navigation";
import { routing, type Locale } from "@/i18n/routing";

/** The address of a public page in every language, for search engines ("x-default": the default language). */
export function languageAlternates(path: string): Record<string, string> {
  return {
    ...Object.fromEntries(routing.locales.map((locale) => [locale, getPathname({ href: path, locale })])),
    "x-default": getPathname({ href: path, locale: routing.defaultLocale }),
  };
}

/** The picture shown when a page is shared (public/social/, 1200 × 630). */
export function socialImage(locale: Locale) {
  const name = locale === "hi" ? site.nameHi : site.name;
  return { url: `/social/${locale}.png`, width: 1200, height: 630, alt: name };
}

/**
 * Metadata of a public page: title, description, its one address without filters (canonical), the same page in the
 * other language, and the preview shown when someone shares it (Open Graph, also used by WhatsApp).
 */
export function pageMetadata({
  path,
  locale,
  title,
  description,
  fullTitle = false,
}: {
  path: string;
  locale: string;
  title: string;
  description: string;
  /** The title already contains the brand name. */
  fullTitle?: boolean;
}): Metadata {
  const language: Locale = locale === "hi" ? "hi" : "en";
  const url = getPathname({ href: path, locale: language });
  return {
    title: fullTitle ? { absolute: title } : title,
    description,
    alternates: { canonical: url, languages: languageAlternates(path) },
    openGraph: {
      type: "website",
      siteName: language === "hi" ? site.nameHi : site.name,
      locale: language === "hi" ? "hi_IN" : "en_IN",
      title,
      description,
      url,
      images: [socialImage(language)],
    },
    twitter: { card: "summary_large_image" },
  };
}
