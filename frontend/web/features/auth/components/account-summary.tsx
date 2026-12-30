import {
  Bell,
  CalendarCheck,
  ChevronRight,
  Hammer,
  MapPin,
  MessageSquareText,
  Pencil,
  ReceiptIndianRupee,
  Settings,
  ShieldCheck,
} from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import type { ReactNode } from "react";
import { Badge } from "@/components/ui/badge";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { hasAdminAccess, isProvider } from "@/config/permissions";
import { localizedName } from "@/features/catalog";
import { getRegions } from "@/features/catalog/server";
import { Link, redirect } from "@/i18n/navigation";
import { formatIndianPhone } from "@/lib/format-phone";
import { CUSTOMER_ONBOARDING_PATH, LOGIN_PATH } from "../config/routes";
import { requireSession } from "../queries/get-current-user";
import { SignOutButton } from "./sign-out-button";

const extraRoles = ["provider", "admin"] as const;

/** The signed-in user's profile and the places they use most. Reads the session, so render inside <Suspense>. */
export async function AccountSummary() {
  const [user, regions, t, locale] = await Promise.all([
    requireSession(),
    getRegions("customers"),
    getTranslations("auth.account"),
    getLocale(),
  ]);
  if (!user) {
    redirect({ href: { pathname: LOGIN_PATH, query: { next: "/account" } }, locale });
    return null;
  }
  const roles = extraRoles.filter((role) => user.roles.includes(role));
  const isAdmin = hasAdminAccess(user.permissions);
  const isProfessional = isProvider(user.roles);
  // Professionals and admins are asked for their customer details only when they book something themselves.
  if (user.needsOnboarding && !isAdmin && !isProfessional) {
    redirect({ href: CUSTOMER_ONBOARDING_PATH, locale });
    return null;
  }

  const city = regions.find((r) => r.id === user.homeRegionId);
  const name = user.displayName ?? formatIndianPhone(user.phone);
  const initials = name
    .split(/\s+/)
    .slice(0, 2)
    .map((part) => part.charAt(0).toUpperCase())
    .join("");

  return (
    <div className="flex flex-col gap-6">
      <Card className="flex flex-col gap-5 p-5 sm:p-6">
        <div className="flex flex-wrap items-center gap-4">
          <span
            aria-hidden="true"
            className="grid size-14 shrink-0 place-items-center rounded-full bg-primary text-lg font-bold text-primary-foreground"
          >
            {initials}
          </span>
          <div className="min-w-0 flex-1 basis-40">
            <p className="text-sm text-muted-foreground">{t("welcome")}</p>
            <p className="text-xl font-bold break-words">{name}</p>
            {roles.length > 0 && (
              <div className="mt-1 flex flex-wrap gap-1.5">
                {roles.map((role) => (
                  <Badge key={role} variant={role === "admin" ? "accent" : "neutral"}>
                    {role === "admin" && <ShieldCheck className="size-3" aria-hidden="true" />}
                    {t(`role.${role}`)}
                  </Badge>
                ))}
              </div>
            )}
          </div>
          <Link href="/account/settings" className={buttonVariants({ variant: "outline" })}>
            <Pencil aria-hidden="true" />
            {t("editProfile")}
          </Link>
        </div>
        <dl className="grid gap-4 border-t border-border pt-4 sm:grid-cols-3">
          <div>
            <dt className="text-sm text-muted-foreground">{t("phone")}</dt>
            <dd className="font-semibold">{formatIndianPhone(user.phone)}</dd>
          </div>
          <div>
            <dt className="text-sm text-muted-foreground">{t("city")}</dt>
            <dd className="font-semibold">{city ? localizedName(city, locale) : t("cityNotSet")}</dd>
          </div>
          <div>
            <dt className="text-sm text-muted-foreground">{t("language")}</dt>
            <dd className="font-semibold">{user.preferredLocale === "hi" ? "हिन्दी" : "English"}</dd>
          </div>
        </dl>
      </Card>

      <nav aria-label={t("shortcuts")}>
        <ul className="grid gap-3 sm:grid-cols-2">
          {isAdmin && (
            <Shortcut
              href="/admin"
              icon={<ShieldCheck />}
              title={t("links.admin")}
              text={t("links.adminText")}
            />
          )}
          {isProfessional && (
            <Shortcut
              href="/provider"
              icon={<Hammer />}
              title={t("links.provider")}
              text={t("links.providerText")}
            />
          )}
          <Shortcut
            href="/customer/bookings"
            icon={<CalendarCheck />}
            title={t("links.bookings")}
            text={t("links.bookingsText")}
          />
          <Shortcut
            href={{ pathname: "/customer/bookings", query: { past: "true" } }}
            icon={<ReceiptIndianRupee />}
            title={t("links.receipts")}
            text={t("links.receiptsText")}
          />
          <Shortcut
            href="/account/addresses"
            icon={<MapPin />}
            title={t("links.addresses")}
            text={t("links.addressesText")}
          />
          <Shortcut
            href="/customer/notifications"
            icon={<Bell />}
            title={t("links.notifications")}
            text={t("links.notificationsText")}
          />
          <Shortcut
            href="/account/feedback"
            icon={<MessageSquareText />}
            title={t("links.feedback")}
            text={t("links.feedbackText")}
          />
          <Shortcut
            href="/account/settings"
            icon={<Settings />}
            title={t("links.settings")}
            text={t("links.settingsText")}
          />
        </ul>
      </nav>

      <div className="flex flex-wrap gap-3">
        <SignOutButton variant="outline" />
      </div>
    </div>
  );
}

function Shortcut({
  href,
  icon,
  title,
  text,
}: {
  href: string | { pathname: string; query: Record<string, string> };
  icon: ReactNode;
  title: string;
  text: string;
}) {
  return (
    <li>
      <Link
        href={href}
        className="flex h-full items-center gap-3 rounded-(--radius-card) border border-border bg-surface p-4 transition-colors hover:border-primary/40 focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
      >
        <span
          aria-hidden="true"
          className="grid size-10 shrink-0 place-items-center rounded-full bg-primary/10 text-primary [&>svg]:size-5"
        >
          {icon}
        </span>
        <span className="min-w-0 flex-1">
          <span className="block font-semibold">{title}</span>
          <span className="block text-sm text-muted-foreground">{text}</span>
        </span>
        <ChevronRight className="size-5 shrink-0 text-muted-foreground" aria-hidden="true" />
      </Link>
    </li>
  );
}
