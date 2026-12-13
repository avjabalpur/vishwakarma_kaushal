import { bookingPath } from "./paths";

/** A receipt exists once a booking is completed (its total is final). */
export function receiptPath(bookingId: string): string {
  return `${bookingPath("customer", bookingId)}/receipt`;
}
