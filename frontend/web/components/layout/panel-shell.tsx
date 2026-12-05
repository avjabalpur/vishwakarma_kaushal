import { Suspense, type ReactNode } from "react";
import { Wordmark } from "@/components/shared/wordmark";
import { LanguageSwitcher } from "@/components/shared/language-switcher";
import { PanelMobileNav } from "./panel-mobile-nav";
import { PanelNavLink } from "./panel-nav-link";

export type PanelNavItem = {
  href: string;
  label: string;
  icon: ReactNode;
  /** Match only the exact path (e.g. the dashboard), not its children. */
  exact?: boolean;
};

type PanelShellProps = {
  /** e.g. "Vishwakarma Kaushal Admin" or "Vishwakarma Kaushal Professional". */
  areaName: string;
  navLabel: string;
  items: PanelNavItem[];
  /** Account area (sign-out etc.); rendered in the sidebar footer and the mobile bar. */
  account: ReactNode;
  children: ReactNode;
};

/**
 * Shared shell for signed-in work areas (admin panel, provider panel): sidebar navigation on large screens,
 * a top bar with a drawer on small screens. Knows nothing about admin or providers: items are passed in.
 */
export function PanelShell({ areaName, navLabel, items, account, children }: PanelShellProps) {
  const links = items.map((item) => (
    <li key={item.href}>
      <PanelNavLink href={item.href} exact={item.exact}>
        <span aria-hidden="true" className="[&>svg]:size-5">
          {item.icon}
        </span>
        {item.label}
      </PanelNavLink>
    </li>
  ));
  // The active link and the language switcher read the current URL, so they stream in (needed for dynamic
  // routes such as /admin/users/[id]); the fallback shows the same items without the active highlight.
  const fallbackLinks = items.map((item) => (
    <li key={item.href}>
      <span className="flex h-11 items-center gap-3 rounded-lg px-3 text-sm font-medium text-white/80">
        <span aria-hidden="true" className="[&>svg]:size-5">
          {item.icon}
        </span>
        {item.label}
      </span>
    </li>
  ));
  const navList = (
    <Suspense fallback={<ul className="flex flex-col gap-1">{fallbackLinks}</ul>}>
      <ul className="flex flex-col gap-1">{links}</ul>
    </Suspense>
  );
  const languageSwitcher = (
    <Suspense fallback={<div className="h-11" />}>
      <LanguageSwitcher className="justify-start text-white hover:bg-white/10" />
    </Suspense>
  );

  return (
    <div className="flex min-h-dvh flex-col lg:flex-row">
      <aside className="sticky top-0 hidden h-dvh w-64 shrink-0 flex-col gap-6 bg-navy-950 p-4 text-white lg:flex">
        <div className="flex flex-col gap-1 px-2 pt-1">
          <Wordmark tone="light" />
          <p className="text-xs font-semibold tracking-wide text-accent uppercase">{areaName}</p>
        </div>
        <nav aria-label={navLabel} className="flex-1 overflow-y-auto">
          {navList}
        </nav>
        <div className="flex flex-col gap-2 border-t border-white/10 pt-4">
          {languageSwitcher}
          {account}
        </div>
      </aside>

      <div className="sticky top-0 z-40 flex h-14 items-center justify-between bg-navy-950 px-4 text-white lg:hidden">
        <div className="flex items-center gap-2">
          <PanelMobileNav navLabel={navLabel} areaName={areaName}>
            {navList}
            <div className="mt-4 flex flex-col gap-2 border-t border-white/10 pt-4">
              {languageSwitcher}
              {account}
            </div>
          </PanelMobileNav>
          <span className="text-sm font-semibold">{areaName}</span>
        </div>
      </div>

      <main id="main" className="flex min-w-0 flex-1 flex-col bg-background">
        <div className="mx-auto flex w-full max-w-6xl flex-1 flex-col gap-6 px-4 py-6 sm:px-6 lg:px-8 lg:py-8">
          {children}
        </div>
      </main>
    </div>
  );
}
