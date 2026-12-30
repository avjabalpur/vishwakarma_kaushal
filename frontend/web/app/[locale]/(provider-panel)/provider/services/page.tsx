import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { ApprovedOnly, ProviderServicesEditor } from "@/features/provider-panel/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("providerPanel.services"))("title") };
}

export default async function ProviderServicesPage() {
  const t = await getTranslations("providerPanel.services");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <ApprovedOnly>
          <ProviderServicesEditor />
        </ApprovedOnly>
      </Suspense>
    </>
  );
}
