import type { ReactNode } from "react";

/** A page in a panel's navigation. Icons are shown for top-level pages only. */
export type PanelNavItem = {
  href: string;
  label: string;
  icon?: ReactNode;
  /** Match only the exact path (e.g. the dashboard), not its children. */
  exact?: boolean;
};

/** A named group of pages that opens and closes. */
export type PanelNavGroup = {
  id: string;
  label: string;
  icon: ReactNode;
  items: PanelNavItem[];
};

export type PanelNavEntry = PanelNavItem | PanelNavGroup;

export const isNavGroup = (entry: PanelNavEntry): entry is PanelNavGroup => "items" in entry;

export function isActivePath(item: PanelNavItem, pathname: string): boolean {
  return item.exact ? pathname === item.href : pathname === item.href || pathname.startsWith(`${item.href}/`);
}

/** The page for this path and its group: the longest matching link wins (so /admin/city-services is not /admin). */
export function findActive(
  entries: PanelNavEntry[],
  pathname: string,
): { group?: PanelNavGroup; item: PanelNavItem } | null {
  let best: { group?: PanelNavGroup; item: PanelNavItem } | null = null;
  const consider = (item: PanelNavItem, group?: PanelNavGroup) => {
    if (isActivePath(item, pathname) && (!best || item.href.length > best.item.href.length))
      best = { group, item };
  };
  for (const entry of entries) {
    if (isNavGroup(entry)) entry.items.forEach((item) => consider(item, entry));
    else consider(entry);
  }
  return best;
}
