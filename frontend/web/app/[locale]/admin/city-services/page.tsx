import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { CityServicesManager } from "@/features/admin";
import { getAdminRegions } from "@/features/admin/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.cityServices"))("title") };
}

export default async function AdminCityServicesPage({
  searchParams,
}: PageProps<"/[locale]/admin/city-services">) {
  const t = await getTranslations("admin.cityServices");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <CityServices searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function CityServices({
  searchParams,
}: Pick<PageProps<"/[locale]/admin/city-services">, "searchParams">) {
  const [tCommon, regions, params] = await Promise.all([
    getTranslations("common"),
    getAdminRegions(),
    searchParams,
  ]);
  if (!regions) return <EmptyState title={tCommon("noPermission")} />;
  const city = Array.isArray(params.city) ? params.city[0] : params.city;
  return <CityServicesManager regions={regions} initialCityId={city} />;
}
