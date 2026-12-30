import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { AdminReviewsList } from "@/features/reviews/server";
import { readSearchParam } from "@/features/search";
import { readListParams } from "@/lib/list-query";

type SearchParams = PageProps<"/[locale]/admin/reviews">["searchParams"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("reviews.admin"))("title") };
}

export default async function AdminReviewsPage({ searchParams }: PageProps<"/[locale]/admin/reviews">) {
  const t = await getTranslations("reviews.admin");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Reviews searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function Reviews({ searchParams }: { searchParams: SearchParams }) {
  const params = await searchParams;
  return (
    <AdminReviewsList
      filters={{
        status: readSearchParam(params.status),
        ...readListParams(params),
        author: readSearchParam(params.author),
      }}
    />
  );
}
