import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { FeedbackCentre } from "@/features/feedback/server";
import { readSearchParam } from "@/features/search";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("feedback"))("metaTitle") };
}

export default async function ProviderFeedbackPage({
  searchParams,
}: PageProps<"/[locale]/provider/feedback">) {
  const t = await getTranslations("feedback");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Centre searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function Centre({
  searchParams,
}: {
  searchParams: PageProps<"/[locale]/provider/feedback">["searchParams"];
}) {
  const page = Number(readSearchParam((await searchParams).page)) || undefined;
  return <FeedbackCentre source="provider_panel" page={page} />;
}
