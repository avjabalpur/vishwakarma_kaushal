"use client";

import { ChevronRight } from "lucide-react";
import { usePathname } from "@/i18n/navigation";
import { findActive, type PanelNavEntry } from "./panel-nav-types";

/** "Group › Page" for the current page, in the panel's top bar. */
export function PanelBreadcrumb({ entries, label }: { entries: PanelNavEntry[]; label: string }) {
  const active = findActive(entries, usePathname());
  if (!active) return null;
  return (
    <nav aria-label={label}>
      <ol className="flex items-center gap-2 text-sm">
        {active.group && (
          <li className="flex items-center gap-2 text-muted-foreground">
            {active.group.label}
            <ChevronRight className="size-4" aria-hidden="true" />
          </li>
        )}
        <li aria-current="page" className="font-semibold text-foreground">
          {active.item.label}
        </li>
      </ol>
    </nav>
  );
}
