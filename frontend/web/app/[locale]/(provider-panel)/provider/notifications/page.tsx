import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { NotificationList } from "@/features/notifications/server";
import { readSearchParam } from "@/features/search";

type SearchParams = PageProps<"/[locale]/provider/notifications">["searchParams"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("notifications"))("title") };
}

export default async function ProviderNotificationsPage({
  searchParams,
}: PageProps<"/[locale]/provider/notifications">) {
  const t = await getTranslations("notifications");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Notifications searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function Notifications({ searchParams }: { searchParams: SearchParams }) {
  const params = await searchParams;
  return (
    <NotificationList
      page={Number(readSearchParam(params.page)) || undefined}
      pathname="/provider/notifications"
    />
  );
}
