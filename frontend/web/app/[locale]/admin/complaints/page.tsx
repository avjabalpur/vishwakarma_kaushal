import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { AdminComplaintList } from "@/features/complaints/server";
import { readSearchParam } from "@/features/search";
import { readListParams } from "@/lib/list-query";

type SearchParams = PageProps<"/[locale]/admin/complaints">["searchParams"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("complaints.admin"))("title") };
}

export default async function AdminComplaintsPage({ searchParams }: PageProps<"/[locale]/admin/complaints">) {
  const t = await getTranslations("complaints.admin");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Complaints searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function Complaints({ searchParams }: { searchParams: SearchParams }) {
  const params = await searchParams;
  return (
    <AdminComplaintList
      filters={{
        status: readSearchParam(params.status),
        ...readListParams(params),
      }}
    />
  );
}
