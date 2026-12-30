import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { PortfolioEditor } from "@/features/portfolio/server";
import { ApprovedOnly } from "@/features/provider-panel/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("portfolio.editor"))("title") };
}

export default async function ProviderPortfolioPage() {
  const t = await getTranslations("portfolio.editor");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <ApprovedOnly>
          <PortfolioEditor />
        </ApprovedOnly>
      </Suspense>
    </>
  );
}
