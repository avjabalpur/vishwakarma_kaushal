import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { isBalanceFilter } from "@/features/commission";
import { AdminCommissionList } from "@/features/commission/server";
import { readListParams } from "@/lib/list-query";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("commission.admin"))("title") };
}

export default async function AdminCommissionPage({ searchParams }: PageProps<"/[locale]/admin/commission">) {
  const t = await getTranslations("commission.admin");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Content searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function Content({ searchParams }: Pick<PageProps<"/[locale]/admin/commission">, "searchParams">) {
  const params = await searchParams;
  const filter = Array.isArray(params.filter) ? params.filter[0] : params.filter;
  return (
    <AdminCommissionList
      filters={{ ...readListParams(params), filter: isBalanceFilter(filter) ? filter : undefined }}
    />
  );
}
