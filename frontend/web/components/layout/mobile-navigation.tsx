"use client";

import { Menu, X } from "lucide-react";
import { useTranslations } from "next-intl";
import { useEffect, useId, useState } from "react";
import { LanguageSwitcher } from "@/components/shared/language-switcher";
import { mainNavigation } from "@/config/site";
import { Link } from "@/i18n/navigation";

/** Collapsible navigation for small screens. Keyboard accessible; closes when a link is chosen or on Escape. */
export function MobileNavigation() {
  const t = useTranslations("layout");
  const [open, setOpen] = useState(false);
  const panelId = useId();

  useEffect(() => {
    if (!open) return;
    const onKey = (event: KeyboardEvent) => event.key === "Escape" && setOpen(false);
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [open]);

  return (
    <div className="md:hidden">
      <button
        type="button"
        aria-expanded={open}
        aria-controls={panelId}
        aria-label={open ? t("closeMenu") : t("openMenu")}
        onClick={() => setOpen((value) => !value)}
        className="grid size-11 place-items-center rounded-(--radius-control) text-foreground hover:bg-primary/5"
      >
        {open ? <X className="size-6" aria-hidden="true" /> : <Menu className="size-6" aria-hidden="true" />}
      </button>
      {open && (
        <nav
          id={panelId}
          aria-label={t("mainNavigation")}
          className="absolute inset-x-0 top-full border-b border-border bg-surface shadow-(--shadow-card)"
        >
          <ul className="flex flex-col px-4 py-2">
            {mainNavigation.map((item) => (
              <li key={item.href}>
                <Link
                  href={item.href}
                  onClick={() => setOpen(false)}
                  className="flex h-12 items-center rounded-lg px-2 text-base font-medium hover:bg-background"
                >
                  {t(`nav.${item.labelKey}`)}
                </Link>
              </li>
            ))}
            <li className="border-t border-border pt-2 pb-1">
              <LanguageSwitcher className="w-full justify-start px-2" />
            </li>
          </ul>
        </nav>
      )}
    </div>
  );
}
