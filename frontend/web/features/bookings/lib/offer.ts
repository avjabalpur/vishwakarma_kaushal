import type { BookingDetail } from "../types/booking";

/** The welcome-offer discount on a completed booking (0 when there is none or the total was below the minimum). */
export function offerDiscountPaise(booking: BookingDetail): number {
  return Number(booking.offer?.discountPaise ?? 0);
}

/** Referral booking credit used on a completed booking (0 when none). */
export function creditPaise(booking: BookingDetail): number {
  return Number(booking.creditPaise ?? 0);
}

/**
 * What the customer pays the professional: the total less the welcome-offer discount and the referral credit (the
 * platform pays those parts to the professional).
 */
export function payablePaise(totalPaise: number, booking: BookingDetail): number {
  return Math.max(0, totalPaise - offerDiscountPaise(booking) - creditPaise(booking));
}
