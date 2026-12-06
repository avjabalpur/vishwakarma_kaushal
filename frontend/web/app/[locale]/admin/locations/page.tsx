import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { LocationsManager } from "@/features/admin";
import { getAdminRegions } from "@/features/admin/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.locations"))("title") };
}

export default async function AdminLocationsPage() {
  const t = await getTranslations("admin.locations");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Locations />
      </Suspense>
    </>
  );
}

async function Locations() {
  const [tCommon, regions] = await Promise.all([getTranslations("common"), getAdminRegions()]);
  return regions ? <LocationsManager regions={regions} /> : <EmptyState title={tCommon("noPermission")} />;
}
