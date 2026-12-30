import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { notFound } from "next/navigation";
import { Suspense } from "react";
import { PanelPageSkeleton } from "@/components/shared/panel-page-skeleton";
import { AdminBookingDetail, getAdminBooking } from "@/features/bookings/server";

type Params = PageProps<"/[locale]/admin/bookings/[id]">["params"];

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("bookings.admin"))("detailTitle") };
}

export default function AdminBookingPage({ params }: PageProps<"/[locale]/admin/bookings/[id]">) {
  return (
    <Suspense fallback={<PanelPageSkeleton />}>
      <Booking params={params} />
    </Suspense>
  );
}

async function Booking({ params }: { params: Params }) {
  const { id } = await params;
  const view = await getAdminBooking(id);
  if (!view) notFound();
  return <AdminBookingDetail view={view} />;
}
