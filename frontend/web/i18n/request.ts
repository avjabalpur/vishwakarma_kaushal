import { notFound } from "next/navigation";
import * as rootParams from "next/root-params";
import { hasLocale } from "next-intl";
import { getRequestConfig } from "next-intl/server";
import { getMessages } from "./messages";
import { routing } from "./routing";

/** Locale and messages for each request. The locale comes from the [locale] root segment. */
export default getRequestConfig(async ({ locale }) => {
  if (!locale) {
    const fromUrl = await rootParams.locale();
    if (!hasLocale(routing.locales, fromUrl)) {
      notFound();
    }
    locale = fromUrl;
  }

  const resolved = hasLocale(routing.locales, locale) ? locale : routing.defaultLocale;
  return {
    locale: resolved,
    messages: getMessages(resolved),
    timeZone: "Asia/Kolkata",
  };
});
