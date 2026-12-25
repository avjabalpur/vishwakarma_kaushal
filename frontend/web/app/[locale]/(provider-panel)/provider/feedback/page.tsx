import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { FeedbackCentre } from "@/features/feedback/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("feedback"))("metaTitle") };
}

export default async function ProviderFeedbackPage() {
  const t = await getTranslations("feedback");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <FeedbackCentre source="provider_panel" />
      </Suspense>
    </>
  );
}
