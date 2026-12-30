import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { ProviderCommission } from "@/features/commission/server";
import { readListParams } from "@/lib/list-query";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("commission"))("title") };
}

export default async function ProviderPaymentsPage({
  searchParams,
}: PageProps<"/[locale]/provider/payments">) {
  const t = await getTranslations("commission");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Content searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function Content({ searchParams }: Pick<PageProps<"/[locale]/provider/payments">, "searchParams">) {
  return <ProviderCommission list={readListParams(await searchParams)} />;
}
