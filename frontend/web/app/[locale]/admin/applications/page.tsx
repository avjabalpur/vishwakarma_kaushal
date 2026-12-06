import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { ApplicationsList } from "@/features/admin";
import { readSearchParam } from "@/features/search";

type SearchParams = PageProps<"/[locale]/admin/applications">["searchParams"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.applications"))("title") };
}

export default async function AdminApplicationsPage({
  searchParams,
}: PageProps<"/[locale]/admin/applications">) {
  const t = await getTranslations("admin.applications");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Applications searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function Applications({ searchParams }: { searchParams: SearchParams }) {
  const params = await searchParams;
  return (
    <ApplicationsList
      status={readSearchParam(params.status)}
      page={Number(readSearchParam(params.page)) || undefined}
    />
  );
}
