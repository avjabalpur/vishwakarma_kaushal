import { Suspense, type ReactNode } from "react";
import { Wordmark } from "@/components/shared/wordmark";
import { LanguageSwitcher } from "@/components/shared/language-switcher";
import { PanelBreadcrumb } from "./panel-breadcrumb";
import { PanelMobileNav } from "./panel-mobile-nav";
import { PanelNav, PanelNavFallback } from "./panel-nav";
import type { PanelNavEntry } from "./panel-nav-types";

export type { PanelNavEntry, PanelNavGroup, PanelNavItem } from "./panel-nav-types";

type PanelShellProps = {
  /** e.g. "Vishwakarma Kaushal Admin" or "Vishwakarma Kaushal Professional". */
  areaName: string;
  navLabel: string;
  breadcrumbLabel: string;
  /** Every page of the panel, top-level pages and groups. Used for the breadcrumb and while the menu loads. */
  entries: PanelNavEntry[];
  /** The menu itself, when it differs from `entries` (e.g. only the pages the user may open). */
  nav?: ReactNode;
  /** Right side of the top bar (e.g. notifications and the account menu); also shown in the phone bar. */
  actions: ReactNode;
  children: ReactNode;
};

/**
 * Shared shell for signed-in work areas (admin panel, provider panel). Large screens: sidebar navigation, and a top bar
 * with where you are, the language switch and the actions. Small screens: a dark bar with the menu drawer and the
 * actions. Knows nothing about admin or providers: entries and actions are passed in.
 */
export function PanelShell({
  areaName,
  navLabel,
  breadcrumbLabel,
  entries,
  nav,
  actions,
  children,
}: PanelShellProps) {
  // The menu reads the current URL, so it streams in (needed for dynamic routes such as /admin/users/[id]); the
  // fallback shows the same entries without the current page highlighted.
  const navList = (
    <Suspense fallback={<PanelNavFallback entries={entries} />}>
      {nav ?? <PanelNav entries={entries} />}
    </Suspense>
  );

  return (
    <div className="flex min-h-dvh flex-col lg:flex-row">
      <aside className="sticky top-0 hidden h-dvh w-64 shrink-0 flex-col gap-6 bg-navy-950 p-4 text-white lg:flex">
        <div className="flex flex-col gap-1 px-2 pt-1">
          <Wordmark tone="light" />
          <p className="text-xs font-semibold tracking-wide text-accent uppercase">{areaName}</p>
        </div>
        <nav aria-label={navLabel} className="-mx-1 flex-1 overflow-y-auto px-1">
          {navList}
        </nav>
      </aside>

      <div className="sticky top-0 z-40 flex h-14 items-center justify-between gap-2 bg-navy-950 px-4 text-white lg:hidden">
        <div className="flex min-w-0 items-center gap-2">
          <PanelMobileNav navLabel={navLabel} areaName={areaName}>
            {navList}
            <div className="mt-4 border-t border-white/10 pt-4">
              <Suspense fallback={<div className="h-11" />}>
                <LanguageSwitcher className="justify-start text-white hover:bg-white/10" />
              </Suspense>
            </div>
          </PanelMobileNav>
          <span className="truncate text-sm font-semibold">{areaName}</span>
        </div>
        {actions}
      </div>

      <div className="flex min-w-0 flex-1 flex-col bg-background">
        <header className="sticky top-0 z-30 hidden h-16 items-center justify-between gap-4 border-b border-border bg-surface/95 px-6 backdrop-blur supports-backdrop-filter:bg-surface/80 lg:flex lg:px-8">
          <Suspense>
            <PanelBreadcrumb entries={entries} label={breadcrumbLabel} />
          </Suspense>
          <div className="flex items-center gap-2">
            <Suspense fallback={<div className="h-11 w-24" />}>
              <LanguageSwitcher />
            </Suspense>
            {actions}
          </div>
        </header>
        <main id="main" className="flex min-w-0 flex-1 flex-col">
          <div className="mx-auto flex w-full max-w-6xl flex-1 flex-col gap-6 px-4 py-6 sm:px-6 lg:px-8 lg:py-8">
            {children}
          </div>
        </main>
      </div>
    </div>
  );
}
