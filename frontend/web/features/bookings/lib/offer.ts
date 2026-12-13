import type { BookingDetail } from "../types/booking";

/** The welcome-offer discount on a completed booking (0 when there is none or the total was below the minimum). */
export function offerDiscountPaise(booking: BookingDetail): number {
  return Number(booking.offer?.discountPaise ?? 0);
}

/** What the customer pays the professional: the total less the welcome-offer discount (the platform pays that part). */
export function payablePaise(totalPaise: number, booking: BookingDetail): number {
  return Math.max(0, totalPaise - offerDiscountPaise(booking));
}
