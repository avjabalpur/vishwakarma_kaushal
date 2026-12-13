import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { BookingDetailView, getBooking } from "@/features/bookings/server";
import { BookingComplaints } from "@/features/complaints/server";

type Props = PageProps<"/[locale]/customer/bookings/[id]">;

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("bookings.list"))("customerTitle"), robots: { index: false } };
}

export default function CustomerBookingPage({ params }: Props) {
  return (
    <Container className="flex max-w-3xl flex-col gap-6 py-8 sm:py-12">
      <Suspense
        fallback={
          <div className="h-96 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <Booking params={params} />
      </Suspense>
    </Container>
  );
}

async function Booking({ params }: Pick<Props, "params">) {
  const { id } = await params;
  const booking = await getBooking(id);
  if (!booking || booking.viewer !== "customer") notFound();
  return (
    <>
      <BookingDetailView booking={booking} viewer="customer" />
      {/* Problems can be reported once the professional has accepted. */}
      {booking.confirmedAt && <BookingComplaints bookingId={booking.id} />}
    </>
  );
}
