import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { BookingDetailView, getBooking } from "@/features/bookings/server";

type Props = PageProps<"/[locale]/provider/bookings/[id]">;

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("bookings.list"))("providerTitle") };
}

export default function ProviderBookingPage({ params }: Props) {
  return (
    <div className="max-w-3xl">
      <Suspense fallback={<PanelContentSkeleton />}>
        <Booking params={params} />
      </Suspense>
    </div>
  );
}

async function Booking({ params }: Pick<Props, "params">) {
  const { id } = await params;
  const booking = await getBooking(id);
  if (!booking || booking.viewer !== "provider") notFound();
  return <BookingDetailView booking={booking} viewer="provider" />;
}
