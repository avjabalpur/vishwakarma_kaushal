import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { BookingReceipt, getBooking } from "@/features/bookings/server";

type Props = PageProps<"/[locale]/customer/bookings/[id]/receipt">;

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("bookings.receipt"))("title"), robots: { index: false } };
}

/** Receipt of a completed booking, for its customer only. */
export default function BookingReceiptPage({ params }: Props) {
  return (
    <Container className="flex max-w-3xl flex-col gap-6 py-8 sm:py-12 print:max-w-none print:py-0">
      <Suspense
        fallback={
          <div className="h-96 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <Receipt params={params} />
      </Suspense>
    </Container>
  );
}

async function Receipt({ params }: Pick<Props, "params">) {
  const { id } = await params;
  const booking = await getBooking(id);
  if (
    !booking ||
    booking.viewer !== "customer" ||
    booking.status !== "completed" ||
    booking.totalPaise == null
  ) {
    notFound();
  }
  return <BookingReceipt booking={booking} />;
}
