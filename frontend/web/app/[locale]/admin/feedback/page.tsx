import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { AdminFeedbackList } from "@/features/feedback/server";
import { readSearchParam } from "@/features/search";
import { readListParams } from "@/lib/list-query";

type SearchParams = PageProps<"/[locale]/admin/feedback">["searchParams"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("feedback.admin"))("title") };
}

export default async function AdminFeedbackPage({ searchParams }: PageProps<"/[locale]/admin/feedback">) {
  const t = await getTranslations("feedback.admin");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Feedback searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function Feedback({ searchParams }: { searchParams: SearchParams }) {
  const params = await searchParams;
  return (
    <AdminFeedbackList
      filters={{
        status: readSearchParam(params.status),
        ...readListParams(params),
        kind: readSearchParam(params.kind),
      }}
    />
  );
}
