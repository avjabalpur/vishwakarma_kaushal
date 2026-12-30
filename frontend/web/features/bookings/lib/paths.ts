import type { BookingViewer } from "../types/booking";

/** Customer bookings live in the customer area; the professional's in the provider panel. */
export const CUSTOMER_BOOKINGS_PATH = "/customer/bookings";
export const PROVIDER_BOOKINGS_PATH = "/provider/bookings";

export function bookServicePath(providerServiceId: string): string {
  return `/customer/book/${providerServiceId}`;
}

/** Every booking, for admins. */
export const ADMIN_BOOKINGS_PATH = "/admin/bookings";

export function adminBookingPath(id: string): string {
  return `${ADMIN_BOOKINGS_PATH}/${id}`;
}

export function bookingPath(viewer: BookingViewer, id: string): string {
  return `${viewer === "customer" ? CUSTOMER_BOOKINGS_PATH : PROVIDER_BOOKINGS_PATH}/${id}`;
}
