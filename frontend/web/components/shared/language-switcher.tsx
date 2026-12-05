"use client";

import { Languages } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useTransition } from "react";
import { usePathname, useRouter } from "@/i18n/navigation";
import { cn } from "@/lib/cn";

/** Switches between English and Hindi on the same page. */
export function LanguageSwitcher({ className }: { className?: string }) {
  const t = useTranslations("layout");
  const locale = useLocale();
  const pathname = usePathname();
  const router = useRouter();
  const [pending, startTransition] = useTransition();
  const next = locale === "en" ? "hi" : "en";

  return (
    <button
      type="button"
      lang={next}
      aria-label={t("language")}
      disabled={pending}
      onClick={() => startTransition(() => router.replace(pathname, { locale: next }))}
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
