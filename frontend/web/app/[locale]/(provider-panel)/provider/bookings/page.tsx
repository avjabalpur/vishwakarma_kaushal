import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { BookingList } from "@/features/bookings/server";
import { readSearchParam } from "@/features/search";
import { readListParams } from "@/lib/list-query";

type Props = PageProps<"/[locale]/provider/bookings">;

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("bookings.list"))("providerTitle") };
}

export default async function ProviderBookingsPage({ searchParams }: Props) {
  const t = await getTranslations("bookings.list");
  return (
    <>
      <PageHeader title={t("providerTitle")} description={t("providerDescription")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <List searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function List({ searchParams }: Pick<Props, "searchParams">) {
  const query = await searchParams;
  return (
    <BookingList
      viewer="provider"
      past={readSearchParam(query.past) === "true"}
      list={readListParams(query)}
    />
  );
}
