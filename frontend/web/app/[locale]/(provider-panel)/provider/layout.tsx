import {
  Bell,
  BriefcaseBusiness,
  CalendarCheck,
  LayoutDashboard,
  UserRound,
  Images,
  MessageSquareText,
  Wallet,
} from "lucide-react";
import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PanelShell } from "@/components/layout/panel-shell";
import { PanelPageSkeleton } from "@/components/shared/panel-page-skeleton";
import { UserMenu, UserMenuSkeleton } from "@/features/auth";
import { CommissionBanner } from "@/features/commission/server";
import { NotificationBell } from "@/features/notifications/server";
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
 * (/provider/onboarding) lives in the public layout. Same layout as the admin panel: sidebar, and a top bar with
 * where you are, language, notifications and the account menu.
 */
export default async function ProviderPanelLayout({ children }: LayoutProps<"/[locale]/provider">) {
  const [t, tLayout] = await Promise.all([getTranslations("providerPanel"), getTranslations("layout")]);

  return (
    <PanelShell
      areaName={t("areaName")}
      navLabel={tLayout("panel.navigation")}
      breadcrumbLabel={tLayout("panel.breadcrumb")}
      actions={
        <div className="flex items-center gap-1">
          <Suspense fallback={<div className="size-11" />}>
            <NotificationBell href="/provider/notifications" />
          </Suspense>
          <Suspense fallback={<UserMenuSkeleton />}>
            <UserMenu currentPanel="provider" />
          </Suspense>
        </div>
      }
      entries={[
        { href: "/provider", label: t("nav.dashboard"), icon: <LayoutDashboard />, exact: true },
        { href: "/provider/bookings", label: t("nav.bookings"), icon: <CalendarCheck /> },
        { href: "/provider/services", label: t("nav.services"), icon: <BriefcaseBusiness /> },
        { href: "/provider/profile", label: t("nav.profile"), icon: <UserRound /> },
        { href: "/provider/portfolio", label: t("nav.portfolio"), icon: <Images /> },
        { href: "/provider/payments", label: t("nav.payments"), icon: <Wallet /> },
        { href: "/provider/notifications", label: t("nav.notifications"), icon: <Bell /> },
        { href: "/provider/feedback", label: t("nav.feedback"), icon: <MessageSquareText /> },
      ]}
    >
      <Suspense fallback={<PanelPageSkeleton />}>
        <ProviderAccessGate>
          <ProviderAnnouncement />
          <CommissionBanner />
          {children}
        </ProviderAccessGate>
      </Suspense>
    </PanelShell>
  );
}
