import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PanelShell } from "@/components/layout/panel-shell";
import { PanelPageSkeleton } from "@/components/shared/panel-page-skeleton";
import { AdminAccessGate } from "@/features/admin";
import { AdminAccountMenu, AdminNav, getAdminNav } from "@/features/admin/server";
import { UserMenuSkeleton } from "@/features/auth";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("layout");
  return {
    title: { template: `%s | ${t("adminPanel")}`, default: t("adminPanel") },
    robots: { index: false },
  };
}

/**
 * "Vishwakarma Kaushal Admin": every page inside requires an admin permission (checked again by the API).
 * Grouped sidebar with only the pages this admin may open; Settings and the audit log are in the top bar's account menu.
 */
export default async function AdminLayout({ children }: LayoutProps<"/[locale]/admin">) {
  const [t, tLayout, nav] = await Promise.all([
    getTranslations("admin"),
    getTranslations("layout"),
    getAdminNav(),
  ]);

  return (
    <PanelShell
      areaName={t("areaName")}
      navLabel={tLayout("panel.navigation")}
      breadcrumbLabel={tLayout("panel.breadcrumb")}
      entries={[...nav.entries, ...nav.accountLinks]}
      nav={<AdminNav />}
      accountMenu={
        <Suspense fallback={<UserMenuSkeleton />}>
          <AdminAccountMenu />
        </Suspense>
      }
    >
      <Suspense fallback={<PanelPageSkeleton />}>
        <AdminAccessGate>{children}</AdminAccessGate>
      </Suspense>
    </PanelShell>
  );
}
