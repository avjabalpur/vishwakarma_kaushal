import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { ApprovedOnly, ProviderProfileEditor } from "@/features/provider-panel/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("providerPanel.profile"))("title") };
}

export default async function ProviderProfilePage() {
  const t = await getTranslations("providerPanel.profile");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <ApprovedOnly>
          <ProviderProfileEditor />
        </ApprovedOnly>
      </Suspense>
    </>
  );
}
