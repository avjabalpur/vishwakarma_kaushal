import {
  BriefcaseBusiness,
  History,
  LayoutDashboard,
  Megaphone,
  SlidersHorizontal,
  Star,
  Store,
  UsersRound,
} from "lucide-react";
import { getTranslations } from "next-intl/server";
import type { ReactNode } from "react";

/** A page and the permissions that open it (any one; none: every admin). The API checks again. */
type Page = { href: string; label: string; icon?: ReactNode; exact?: boolean; permissions?: string[] };
type Group = { id: string; label: string; icon: ReactNode; items: Page[] };
export type AdminNavEntry = Page | Group;

const isGroup = (entry: AdminNavEntry): entry is Group => "items" in entry;

/**
 * The admin menu: Dashboard, then pages grouped by area. Settings and the audit log sit in the account menu of the top
 * bar (pages used now and then), so the sidebar stays short.
 */
export async function getAdminNav(): Promise<{
  entries: AdminNavEntry[];
  accountLinks: (Page & { icon: ReactNode })[];
}> {
  const t = await getTranslations("admin");
  return {
    entries: [
      { href: "/admin", label: t("nav.dashboard"), icon: <LayoutDashboard />, exact: true },
      {
        id: "professionals",
        label: t("navGroups.professionals"),
        icon: <BriefcaseBusiness />,
        items: [
          { href: "/admin/applications", label: t("nav.applications"), permissions: ["verification.review"] },
          {
            href: "/admin/providers",
            label: t("nav.providers"),
            permissions: ["providers.manage", "provider.suspend"],
          },
          {
            href: "/admin/account-type-requests",
            label: t("nav.accountTypeRequests"),
            permissions: ["providers.manage"],
          },
          {
            href: "/admin/visit-fee-requests",
            label: t("nav.visitFeeRequests"),
            permissions: ["providers.manage"],
          },
          {
            href: "/admin/document-types",
            label: t("nav.documentTypes"),
            permissions: ["verification.types.manage"],
          },
        ],
      },
      {
        id: "catalog",
        label: t("navGroups.catalog"),
        icon: <Store />,
        items: [
          { href: "/admin/categories", label: t("nav.categories"), permissions: ["catalog.manage"] },
          { href: "/admin/locations", label: t("nav.locations"), permissions: ["catalog.manage"] },
          { href: "/admin/city-services", label: t("nav.cityServices"), permissions: ["catalog.manage"] },
        ],
      },
      {
        id: "marketing",
        label: t("navGroups.marketing"),
        icon: <Megaphone />,
        items: [
          {
            href: "/admin/announcements",
            label: t("nav.announcements"),
            permissions: ["announcements.manage"],
          },
          { href: "/admin/promotions", label: t("nav.promotions"), permissions: ["promotions.manage"] },
          { href: "/admin/referrals", label: t("nav.referrals"), permissions: ["referrals.manage"] },
          { href: "/admin/offers", label: t("nav.offers"), permissions: ["referrals.manage"] },
        ],
      },
      {
        id: "marketplace",
        label: t("navGroups.marketplace"),
        icon: <Star />,
        items: [
          { href: "/admin/bookings", label: t("nav.bookings"), permissions: ["marketplace.booking.manage"] },
          { href: "/admin/commission", label: t("nav.commission"), permissions: ["commission.view"] },
          {
            href: "/admin/complaints",
            label: t("nav.complaints"),
            permissions: ["marketplace.complaint.manage"],
          },
          { href: "/admin/reviews", label: t("nav.reviews"), permissions: ["marketplace.review.moderate"] },
          { href: "/admin/feedback", label: t("nav.feedback"), permissions: ["feedback.manage"] },
        ],
      },
      {
        id: "people",
        label: t("navGroups.people"),
        icon: <UsersRound />,
        items: [
          { href: "/admin/users", label: t("nav.users"), permissions: ["users.view"] },
          { href: "/admin/roles", label: t("nav.roles"), permissions: ["users.roles.manage"] },
        ],
      },
    ],
    accountLinks: [
      {
        href: "/admin/settings",
        label: t("nav.settings"),
        icon: <SlidersHorizontal />,
        permissions: ["settings.view"],
      },
      { href: "/admin/audit", label: t("nav.audit"), icon: <History />, permissions: ["audit.view"] },
    ],
  };
}

const allowed = (page: Page, permissions: readonly string[]) =>
  !page.permissions || page.permissions.some((p) => permissions.includes(p));

/** Only the pages this admin may open; a group with none of them is left out. */
export function filterAdminNav<T extends AdminNavEntry>(entries: T[], permissions: readonly string[]): T[] {
  return entries.flatMap((entry) => {
    if (!isGroup(entry)) return allowed(entry, permissions) ? [entry] : [];
    const items = entry.items.filter((item) => allowed(item, permissions));
    return items.length > 0 ? [{ ...entry, items }] : [];
  });
}
