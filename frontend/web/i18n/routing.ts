import { defineRouting } from "next-intl/routing";

/** English is the default and has no URL prefix (/services); Hindi uses /hi (/hi/services). */
export const routing = defineRouting({
  locales: ["en", "hi"],
  defaultLocale: "en",
  localePrefix: "as-needed",
});

export type Locale = (typeof routing.locales)[number];
