import { Bell, BriefcaseBusiness, LayoutDashboard, UserRound } from "lucide-react";
import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PanelShell } from "@/components/layout/panel-shell";
import { PanelPageSkeleton } from "@/components/shared/panel-page-skeleton";
import { PanelAccount } from "@/features/auth";
import { ProviderAccessGate, ProviderAnnouncement } from "@/features/provider-panel/server";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("layout");
  return {
    title: { template: `%s | ${t("providerPanel")}`, default: t("providerPanel") },
    robots: { index: false },
  };
}

/**
 * "Vishwakarma Kaushal Professional": the approved provider's work area. Registration itself
 * (/provider/onboarding) lives in the public layout.
 */
export default async function ProviderPanelLayout({ children }: LayoutProps<"/[locale]/provider">) {
  const [t, tLayout] = await Promise.all([getTranslations("providerPanel"), getTranslations("layout")]);

  return (
    <PanelShell
      areaName={t("areaName")}
      navLabel={tLayout("panel.navigation")}
      account={
        <Suspense>
          <PanelAccount />
        </Suspense>
      }
      entries={[
        { href: "/provider", label: t("nav.dashboard"), icon: <LayoutDashboard />, exact: true },
        { href: "/provider/services", label: t("nav.services"), icon: <BriefcaseBusiness /> },
        { href: "/provider/profile", label: t("nav.profile"), icon: <UserRound /> },
        { href: "/provider/notifications", label: t("nav.notifications"), icon: <Bell /> },
      ]}
    >
      <Suspense fallback={<PanelPageSkeleton />}>
        <ProviderAccessGate>
          <ProviderAnnouncement />
          {children}
        </ProviderAccessGate>
      </Suspense>
    </PanelShell>
  );
}
