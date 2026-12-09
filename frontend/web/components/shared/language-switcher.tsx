"use client";

import { Languages } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useTransition } from "react";
import { useRouter } from "@/i18n/navigation";
import { routing } from "@/i18n/routing";
import { cn } from "@/lib/cn";

/** The current page without its locale prefix, with its query string ("/hi/services?city=x" → "/services?city=x"). */
function currentPath(): string {
  const { pathname, search } = window.location;
  const [, first = "", ...rest] = pathname.split("/");
  const path = (routing.locales as readonly string[]).includes(first) ? `/${rest.join("/")}` : pathname;
  return `${path}${search}`;
}

/**
 * Switches between English and Hindi on the same page, keeping the query string. The address is read when the
 * button is pressed (not while rendering), so pages with ids in the address can be prerendered.
 */
export function LanguageSwitcher({ className }: { className?: string }) {
  const t = useTranslations("layout");
  const locale = useLocale();
  const router = useRouter();
  const [pending, startTransition] = useTransition();
  const next = locale === "en" ? "hi" : "en";

  return (
    <button
      type="button"
      lang={next}
      aria-label={t("language")}
      disabled={pending}
      onClick={() => startTransition(() => router.replace(currentPath(), { locale: next }))}
      className={cn(
        "inline-flex h-11 items-center gap-1.5 rounded-(--radius-control) px-3 text-sm font-semibold text-foreground hover:bg-primary/5 disabled:opacity-60",
        className,
      )}
    >
      <Languages className="size-4" aria-hidden="true" />
      {next === "hi" ? t("switchToHindi") : t("switchToEnglish")}
    </button>
  );
}
