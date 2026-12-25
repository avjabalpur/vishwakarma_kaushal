import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { AccountTypeRequestsList } from "@/features/admin";
import { readSearchParam } from "@/features/search";

type SearchParams = PageProps<"/[locale]/admin/account-type-requests">["searchParams"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.accountTypeRequests"))("title") };
}

export default async function AdminAccountTypeRequestsPage({
  searchParams,
}: PageProps<"/[locale]/admin/account-type-requests">) {
  const t = await getTranslations("admin.accountTypeRequests");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Requests searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function Requests({ searchParams }: { searchParams: SearchParams }) {
  const params = await searchParams;
  return (
    <AccountTypeRequestsList
      status={readSearchParam(params.status)}
      page={Number(readSearchParam(params.page)) || undefined}
    />
  );
}
