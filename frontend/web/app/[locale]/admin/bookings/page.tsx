import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { AdminBookingList, ADMIN_BOOKING_VIEWS, type AdminBookingViewName } from "@/features/bookings/server";
import { readSearchParam } from "@/features/search";

type SearchParams = PageProps<"/[locale]/admin/bookings">["searchParams"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("bookings.admin"))("title") };
}

export default async function AdminBookingsPage({ searchParams }: PageProps<"/[locale]/admin/bookings">) {
  const t = await getTranslations("bookings.admin");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Bookings searchParams={searchParams} />
      </Suspense>
    </>
  );
}

async function Bookings({ searchParams }: { searchParams: SearchParams }) {
  const params = await searchParams;
  const view = readSearchParam(params.view);
  return (
    <AdminBookingList
      filters={{
        view: ADMIN_BOOKING_VIEWS.includes(view as AdminBookingViewName)
          ? (view as AdminBookingViewName)
          : "current",
        status: readSearchParam(params.status),
        search: readSearchParam(params.search),
        page: Number(readSearchParam(params.page)) || undefined,
      }}
    />
  );
}
