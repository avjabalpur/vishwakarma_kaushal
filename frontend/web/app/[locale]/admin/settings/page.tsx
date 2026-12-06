import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { SettingsManager } from "@/features/admin";
import { getAdminSettings } from "@/features/admin/server";
import { getCurrentUser } from "@/features/auth/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.settings"))("title") };
}

export default async function AdminSettingsPage() {
  const t = await getTranslations("admin.settings");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Settings />
      </Suspense>
    </>
  );
}

async function Settings() {
  const [tCommon, settings, user] = await Promise.all([
    getTranslations("common"),
    getAdminSettings(),
    getCurrentUser(),
  ]);
  return settings ? (
    <SettingsManager settings={settings} canManage={Boolean(user?.permissions.includes("settings.manage"))} />
  ) : (
    <EmptyState title={tCommon("noPermission")} />
  );
}
