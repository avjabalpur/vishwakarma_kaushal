import type { BookingViewer } from "../types/booking";

/** Customer bookings live in the customer area; the professional's in the provider panel. */
export const CUSTOMER_BOOKINGS_PATH = "/customer/bookings";
export const PROVIDER_BOOKINGS_PATH = "/provider/bookings";

export function bookServicePath(providerServiceId: string): string {
  return `/customer/book/${providerServiceId}`;
}

export function bookingPath(viewer: BookingViewer, id: string): string {
  return `${viewer === "customer" ? CUSTOMER_BOOKINGS_PATH : PROVIDER_BOOKINGS_PATH}/${id}`;
}
