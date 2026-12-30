"use client";

import {
  BriefcaseBusiness,
  CalendarCheck,
  ChevronDown,
  CircleUserRound,
  Globe,
  Hammer,
  LogOut,
  MessageSquareText,
  Settings,
  ShieldCheck,
} from "lucide-react";
import { useTranslations } from "next-intl";
import { Fragment, useEffect, useId, useRef, useState, type KeyboardEvent, type ReactNode } from "react";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { useSignOut } from "../hooks/use-sign-out";

/** Extra links shown first, e.g. a work area's settings and audit log. */
export type UserMenuLink = { href: string; label: string; icon: ReactNode };

type UserMenuDropdownProps = {
  name: string;
  /** Formatted phone number, shown under the name. */
  phone: string;
  showAdminPanel: boolean;
  /** "panel": has the provider role; "register": may still register as a professional. */
  professional: "panel" | "register";
  /** The work area this menu sits in: its own link is left out and "Back to website" is added. */
  currentPanel?: "admin" | "provider";
  panelLinks?: UserMenuLink[];
  panelLinksLabel?: string;
};

/** Initials for the avatar: "Ramesh Kumar" → "RK"; a phone number → its last two digits. */
function initialsOf(name: string): string {
  const words = name
    .trim()
    .split(/\s+/)
    .filter((w) => /\p{L}/u.test(w));
  if (words.length === 0) return name.replace(/\D/g, "").slice(-2) || "?";
  return words
    .slice(0, 2)
    .map((w) => Array.from(w)[0])
    .join("")
    .toUpperCase();
}

const itemClass =
  "flex h-11 w-full items-center gap-3 rounded-lg px-3 text-sm font-medium text-foreground outline-none hover:bg-background focus-visible:bg-background focus-visible:ring-2 focus-visible:ring-ring [&>svg]:size-[18px] [&>svg]:shrink-0 [&>svg]:text-muted-foreground";

/**
 * Account dropdown in the site header: who is signed in, links to their account, settings and work areas
 * (admin / professional panel), and sign out. Follows the WAI-ARIA menu button pattern.
 */
export function UserMenuDropdown({
  name,
  phone,
  showAdminPanel,
  professional,
  currentPanel,
  panelLinks = [],
  panelLinksLabel,
}: UserMenuDropdownProps) {
  const t = useTranslations("layout");
  const [open, setOpen] = useState(false);
  const { signOut, pending } = useSignOut();
  const rootRef = useRef<HTMLDivElement>(null);
  const triggerRef = useRef<HTMLButtonElement>(null);
  const menuRef = useRef<HTMLDivElement>(null);
  const menuId = useId();
  const triggerId = useId();
  const initials = initialsOf(name);
  const inPanel = currentPanel !== undefined;

  const items = () => Array.from(menuRef.current?.querySelectorAll<HTMLElement>('[role="menuitem"]') ?? []);

  function close(returnFocus = true) {
    setOpen(false);
    if (returnFocus) triggerRef.current?.focus();
  }

  // Focus the first item on open; close when clicking or tapping outside.
  useEffect(() => {
    if (!open) return;
    items()[0]?.focus();
    const onPointerDown = (event: PointerEvent) => {
      if (!rootRef.current?.contains(event.target as Node)) setOpen(false);
    };
    document.addEventListener("pointerdown", onPointerDown);
    return () => document.removeEventListener("pointerdown", onPointerDown);
  }, [open]);

  function onMenuKeyDown(event: KeyboardEvent<HTMLDivElement>) {
    const list = items();
    const index = list.indexOf(document.activeElement as HTMLElement);
    const focusAt = (i: number) => list[(i + list.length) % list.length]?.focus();
    switch (event.key) {
      case "ArrowDown":
        event.preventDefault();
        focusAt(index + 1);
        break;
      case "ArrowUp":
        event.preventDefault();
        focusAt(index - 1);
        break;
      case "Home":
        event.preventDefault();
        focusAt(0);
        break;
      case "End":
        event.preventDefault();
        focusAt(list.length - 1);
        break;
      case "Escape":
        event.preventDefault();
        close();
        break;
      case "Tab":
        close(false);
        break;
    }
  }

  const link = (href: string, icon: ReactNode, label: string) => (
    <Link href={href} role="menuitem" tabIndex={-1} className={itemClass} onClick={() => close(false)}>
      {icon}
      {label}
    </Link>
  );

  return (
    <div ref={rootRef} className="relative">
      <button
        ref={triggerRef}
        id={triggerId}
        type="button"
        aria-haspopup="menu"
        aria-expanded={open}
        aria-controls={open ? menuId : undefined}
        aria-label={`${t("accountMenu")}: ${name}`}
        onClick={() => setOpen((value) => !value)}
        onKeyDown={(event) => {
          if (event.key === "ArrowDown" && !open) {
            event.preventDefault();
            setOpen(true);
          }
        }}
        className={cn(
          "flex size-11 items-center justify-center gap-2 rounded-full border border-border bg-surface text-sm font-semibold text-foreground transition-colors hover:border-primary/30 hover:bg-background focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none sm:w-auto sm:py-1 sm:pr-2 sm:pl-1",
          open && "border-primary/30 bg-background",
        )}
      >
        <Avatar initials={initials} />
        <span className="hidden max-w-32 truncate sm:inline">{name}</span>
        <ChevronDown
          aria-hidden="true"
          className={cn(
            "hidden size-4 text-muted-foreground transition-transform motion-reduce:transition-none sm:block",
            open && "rotate-180",
          )}
        />
      </button>

      {open && (
        <div
          ref={menuRef}
          id={menuId}
          role="menu"
          aria-labelledby={triggerId}
          onKeyDown={onMenuKeyDown}
          className="absolute top-full right-0 z-50 mt-2 w-72 max-w-[calc(100vw-5rem)] origin-top-right rounded-2xl border border-border bg-surface p-2 shadow-(--shadow-popover) motion-safe:animate-menu-in"
        >
          <div className="flex items-center gap-3 rounded-xl bg-background px-3 py-3">
            <Avatar initials={initials} size="lg" />
            <div className="min-w-0">
              <p className="truncate font-semibold">{name}</p>
              <p className="truncate text-sm text-muted-foreground">{phone}</p>
            </div>
          </div>

          {panelLinks.length > 0 && (
            <div role="group" aria-label={panelLinksLabel} className="mt-2 flex flex-col">
              {panelLinks.map((item) => (
                <Fragment key={item.href}>{link(item.href, item.icon, item.label)}</Fragment>
              ))}
            </div>
          )}

          <div
            role="group"
            className={cn("mt-2 flex flex-col", panelLinks.length > 0 && "border-t border-border pt-2")}
          >
            {inPanel && link("/", <Globe />, t("panel.backToSite"))}
            {link("/account", <CircleUserRound />, t("account"))}
            {!inPanel && link("/customer/bookings", <CalendarCheck />, t("myBookings"))}
            {link("/account/settings", <Settings />, inPanel ? t("accountSettings") : t("settings"))}
            {!inPanel && link("/account/feedback", <MessageSquareText />, t("feedback"))}
          </div>

          {(showAdminPanel && currentPanel !== "admin") || currentPanel !== "provider" ? (
            <div
              role="group"
              aria-label={t("workspaces")}
              className="mt-2 flex flex-col border-t border-border pt-2"
            >
              {showAdminPanel && currentPanel !== "admin" && link("/admin", <ShieldCheck />, t("adminPanel"))}
              {currentPanel !== "provider" &&
                (professional === "panel"
                  ? link("/provider", <BriefcaseBusiness />, t("providerPanel"))
                  : link("/provider/onboarding", <Hammer />, t("becomeProfessional")))}
            </div>
          ) : null}

          <div className="mt-2 border-t border-border pt-2">
            <button
              type="button"
              role="menuitem"
              tabIndex={-1}
              disabled={pending}
              onClick={signOut}
              className={cn(itemClass, "text-danger-strong disabled:opacity-60 [&>svg]:text-danger-strong")}
            >
              <LogOut />
              {t("signOut")}
            </button>
          </div>
        </div>
      )}
    </div>
  );
}

function Avatar({ initials, size = "sm" }: { initials: string; size?: "sm" | "lg" }) {
  return (
    <span
      aria-hidden="true"
      className={cn(
        "grid shrink-0 place-items-center rounded-full bg-primary font-bold text-primary-foreground",
        size === "sm" ? "size-9 text-xs" : "size-11 text-sm",
      )}
    >
      {initials}
    </span>
  );
}
