import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { AdminProviderCommission } from "@/features/commission/server";
import { readListParams } from "@/lib/list-query";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("commission.admin"))("providerTitle") };
}

export default function AdminProviderCommissionPage({
  params,
  searchParams,
}: PageProps<"/[locale]/admin/commission/[id]">) {
  return (
    <Suspense fallback={<PanelContentSkeleton />}>
      <Content params={params} searchParams={searchParams} />
    </Suspense>
  );
}

async function Content({ params, searchParams }: PageProps<"/[locale]/admin/commission/[id]">) {
  const [{ id }, query] = await Promise.all([params, searchParams]);
  return <AdminProviderCommission providerId={id} list={readListParams(query)} />;
}
