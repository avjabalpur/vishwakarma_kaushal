import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { VisitFeeRequestsList } from "@/features/admin";
import { readSearchParam } from "@/features/search";

type SearchParams = PageProps<"/[locale]/admin/visit-fee-requests">["searchParams"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.visitFeeRequests"))("title") };
}

export default async function AdminVisitFeeRequestsPage({
  searchParams,
}: PageProps<"/[locale]/admin/visit-fee-requests">) {
  const t = await getTranslations("admin.visitFeeRequests");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Requests searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function Requests({ searchParams }: { searchParams: SearchParams }) {
  const params = await searchParams;
  return (
    <VisitFeeRequestsList
      status={readSearchParam(params.status)}
      page={Number(readSearchParam(params.page)) || undefined}
    />
  );
}
