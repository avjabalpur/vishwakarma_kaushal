"use client";

import { Menu, X } from "lucide-react";
import { useTranslations } from "next-intl";
import { useEffect, useId, useState, type ReactNode } from "react";

/** Drawer for panel navigation on small screens. Closes on Escape or when a link inside is clicked. */
export function PanelMobileNav({
  navLabel,
  areaName,
  children,
}: {
  navLabel: string;
  areaName: string;
  children: ReactNode;
}) {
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
    <>
      <button
        type="button"
        aria-expanded={open}
        aria-controls={panelId}
        aria-label={open ? t("closeMenu") : t("openMenu")}
        onClick={() => setOpen((value) => !value)}
        className="grid size-11 shrink-0 place-items-center rounded-lg hover:bg-white/10"
      >
        {open ? <X className="size-5" aria-hidden="true" /> : <Menu className="size-5" aria-hidden="true" />}
      </button>
      {open && (
        <div className="fixed inset-0 top-14 z-50 flex">
          <nav
            id={panelId}
            aria-label={navLabel}
            onClick={(event) => (event.target as HTMLElement).closest("a") && setOpen(false)}
            className="w-72 max-w-[85vw] overflow-y-auto bg-navy-950 p-4 text-white"
          >
            <p className="mb-3 px-2 text-xs font-semibold tracking-wide text-accent uppercase">{areaName}</p>
            {children}
          </nav>
          <button
            type="button"
            aria-label={t("closeMenu")}
            className="flex-1 bg-black/40"
            onClick={() => setOpen(false)}
          />
        </div>
      )}
    </>
  );
}
