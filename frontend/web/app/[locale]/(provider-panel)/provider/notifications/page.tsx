import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { PageHeader } from "@/components/shared/page-header";
import { NotificationList } from "@/features/notifications/server";
import { readSearchParam } from "@/features/search";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("notifications"))("title") };
}

export default async function ProviderNotificationsPage({
  searchParams,
}: PageProps<"/[locale]/provider/notifications">) {
  const [t, params] = await Promise.all([getTranslations("notifications"), searchParams]);
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <NotificationList
        page={Number(readSearchParam(params.page)) || undefined}
        pathname="/provider/notifications"
      />
    </>
  );
}
