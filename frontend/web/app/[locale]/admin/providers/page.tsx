import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { ProvidersList } from "@/features/admin";
import { readSearchParam } from "@/features/search";

type SearchParams = PageProps<"/[locale]/admin/providers">["searchParams"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.providers"))("title") };
}

export default async function AdminProvidersPage({ searchParams }: PageProps<"/[locale]/admin/providers">) {
  const t = await getTranslations("admin.providers");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Providers searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function Providers({ searchParams }: { searchParams: SearchParams }) {
  const params = await searchParams;
  return (
    <ProvidersList
      filters={{
        search: readSearchParam(params.search),
        status: readSearchParam(params.status),
        regionId: readSearchParam(params.regionId),
        categoryId: readSearchParam(params.categoryId),
        followUp: readSearchParam(params.followUp),
        page: Number(readSearchParam(params.page)) || undefined,
      }}
    />
  );
}
