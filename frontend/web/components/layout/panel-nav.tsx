"use client";

import { ChevronRight } from "lucide-react";
import { useId, useSyncExternalStore } from "react";
import { usePathname } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import {
  findActive,
  isNavGroup,
  type PanelNavEntry,
  type PanelNavGroup,
  type PanelNavItem,
} from "./panel-nav-types";
import { PanelNavLink } from "./panel-nav-link";

/** Which groups the user opened or closed, kept in this browser. */
const STORAGE_KEY = "vk-panel-nav";
const CHANGE_EVENT = "vk-panel-nav-change";

function subscribe(onChange: () => void) {
  window.addEventListener("storage", onChange);
  window.addEventListener(CHANGE_EVENT, onChange);
  return () => {
    window.removeEventListener("storage", onChange);
    window.removeEventListener(CHANGE_EVENT, onChange);
  };
}

function readChoices(raw: string): Record<string, boolean> {
  try {
    const parsed: unknown = JSON.parse(raw || "{}");
    return parsed && typeof parsed === "object" ? (parsed as Record<string, boolean>) : {};
  } catch {
    return {};
  }
}

/**
 * Panel navigation with groups that open and close. A group opens by itself when it holds the current page, unless
 * the user closed it; the user's choices are remembered in this browser.
 */
export function PanelNav({ entries }: { entries: PanelNavEntry[] }) {
  const pathname = usePathname();
  const active = findActive(entries, pathname);
  const raw = useSyncExternalStore(
    subscribe,
    () => window.localStorage.getItem(STORAGE_KEY) ?? "",
    () => "",
  );
  const choices = readChoices(raw);

  const setOpen = (id: string, open: boolean) => {
    window.localStorage.setItem(STORAGE_KEY, JSON.stringify({ ...choices, [id]: open }));
    window.dispatchEvent(new Event(CHANGE_EVENT));
  };

  return (
    <ul className="flex flex-col gap-1">
      {entries.map((entry) =>
        isNavGroup(entry) ? (
          <NavGroup
            key={entry.id}
            group={entry}
            activeItem={active?.group === entry ? active.item : undefined}
            open={choices[entry.id] ?? active?.group === entry}
            onToggle={(open) => setOpen(entry.id, open)}
          />
        ) : (
          <li key={entry.href}>
            <PanelNavLink href={entry.href} active={active?.item === entry}>
              <span aria-hidden="true" className="[&>svg]:size-5">
                {entry.icon}
              </span>
              {entry.label}
            </PanelNavLink>
          </li>
        ),
      )}
    </ul>
  );
}

function NavGroup({
  group,
  activeItem,
  open,
  onToggle,
}: {
  group: PanelNavGroup;
  activeItem?: PanelNavItem;
  open: boolean;
  onToggle: (open: boolean) => void;
}) {
  const listId = useId();
  return (
    <li>
      <button
        type="button"
        aria-expanded={open}
        aria-controls={listId}
        onClick={() => onToggle(!open)}
        className={cn(
          "flex h-11 w-full items-center gap-3 rounded-lg px-3 text-left text-sm font-medium text-white/75 hover:bg-white/10 hover:text-white focus-visible:ring-2 focus-visible:ring-accent focus-visible:outline-none",
          activeItem && !open && "text-white",
        )}
      >
        <span aria-hidden="true" className="[&>svg]:size-5">
          {group.icon}
        </span>
        <span className="flex-1">{group.label}</span>
        {activeItem && !open && <span className="size-2 rounded-full bg-accent" aria-hidden="true" />}
        <ChevronRight
          aria-hidden="true"
          className={cn(
            "size-4 text-white/50 transition-transform motion-reduce:transition-none",
            open && "rotate-90",
          )}
        />
      </button>
      {open && (
        <ul id={listId} className="mt-1 ml-5 flex flex-col gap-0.5 border-l border-white/10 pl-3">
          {group.items.map((item) => (
            <li key={item.href}>
              <PanelNavLink href={item.href} active={item === activeItem} nested>
                {item.label}
              </PanelNavLink>
            </li>
          ))}
        </ul>
      )}
    </li>
  );
}

/** Same layout without the current page, while the address is read (streams in on dynamic routes). */
export function PanelNavFallback({ entries }: { entries: PanelNavEntry[] }) {
  return (
    <ul className="flex flex-col gap-1">
      {entries.map((entry) => (
        <li
          key={isNavGroup(entry) ? entry.id : entry.href}
          className="flex h-11 items-center gap-3 rounded-lg px-3 text-sm font-medium text-white/75"
        >
          <span aria-hidden="true" className="[&>svg]:size-5">
            {entry.icon}
          </span>
          {entry.label}
        </li>
      ))}
    </ul>
  );
}
