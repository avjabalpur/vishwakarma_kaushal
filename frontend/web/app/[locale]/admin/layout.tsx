import {
  BriefcaseBusiness,
  FileCheck2,
  FileStack,
  History,
  LayoutDashboard,
  Megaphone,
  QrCode,
  Gift,
  BadgePercent,
  ListTree,
  MapPinned,
  MapPinCheck,
  ShieldCheck,
  SlidersHorizontal,
  Users,
} from "lucide-react";
import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PanelShell } from "@/components/layout/panel-shell";
import { PanelPageSkeleton } from "@/components/shared/panel-page-skeleton";
import { AdminAccessGate } from "@/features/admin";
import { PanelAccount } from "@/features/auth";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("layout");
  return {
    title: { template: `%s | ${t("adminPanel")}`, default: t("adminPanel") },
    robots: { index: false },
  };
}

/** "Vishwakarma Kaushal Admin": every page inside requires an admin permission (checked again by the API). */
export default async function AdminLayout({ children }: LayoutProps<"/[locale]/admin">) {
  const [t, tLayout] = await Promise.all([getTranslations("admin"), getTranslations("layout")]);

  return (
    <PanelShell
      areaName={t("areaName")}
      navLabel={tLayout("panel.navigation")}
      account={
        <Suspense>
          <PanelAccount />
        </Suspense>
      }
      items={[
        { href: "/admin", label: t("nav.dashboard"), icon: <LayoutDashboard />, exact: true },
        { href: "/admin/applications", label: t("nav.applications"), icon: <FileCheck2 /> },
        { href: "/admin/providers", label: t("nav.providers"), icon: <BriefcaseBusiness /> },
        { href: "/admin/document-types", label: t("nav.documentTypes"), icon: <FileStack /> },
        { href: "/admin/users", label: t("nav.users"), icon: <Users /> },
        { href: "/admin/roles", label: t("nav.roles"), icon: <ShieldCheck /> },
        { href: "/admin/categories", label: t("nav.categories"), icon: <ListTree /> },
        { href: "/admin/locations", label: t("nav.locations"), icon: <MapPinned /> },
        { href: "/admin/city-services", label: t("nav.cityServices"), icon: <MapPinCheck /> },
        { href: "/admin/announcements", label: t("nav.announcements"), icon: <Megaphone /> },
        { href: "/admin/promotions", label: t("nav.promotions"), icon: <QrCode /> },
        { href: "/admin/referrals", label: t("nav.referrals"), icon: <Gift /> },
        { href: "/admin/offers", label: t("nav.offers"), icon: <BadgePercent /> },
        { href: "/admin/settings", label: t("nav.settings"), icon: <SlidersHorizontal /> },
        { href: "/admin/audit", label: t("nav.audit"), icon: <History /> },
      ]}
    >
      <Suspense fallback={<PanelPageSkeleton />}>
        <AdminAccessGate>{children}</AdminAccessGate>
      </Suspense>
    </PanelShell>
  );
}
