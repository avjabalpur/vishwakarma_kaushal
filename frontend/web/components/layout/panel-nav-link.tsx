"use client";

import type { ReactNode } from "react";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";

/** Sidebar link; `active` comes from the navigation, which knows the best match for the current page. */
export function PanelNavLink({
  href,
  active,
  nested,
  children,
}: {
  href: string;
  active: boolean;
  /** A page inside a group: smaller and indented. */
  nested?: boolean;
  children: ReactNode;
}) {
  return (
    <Link
      href={href}
      aria-current={active ? "page" : undefined}
      className={cn(
        "flex items-center gap-3 rounded-lg px-3 text-sm font-medium text-white/75 hover:bg-white/10 hover:text-white focus-visible:ring-2 focus-visible:ring-accent focus-visible:outline-none",
        nested ? "h-10" : "h-11",
        active && "bg-accent text-navy-900 hover:bg-accent hover:text-navy-900",
      )}
    >
      {children}
    </Link>
  );
}
