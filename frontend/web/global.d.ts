import type { Messages } from "@/i18n/messages";
import type { Locale } from "@/i18n/routing";

// Type-safe translations: a typo in t("...") fails the type check.
declare module "next-intl" {
  interface AppConfig {
    Locale: Locale;
    Messages: Messages;
  }
}
