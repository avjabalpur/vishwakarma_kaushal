import type { components } from "@/services/api/schema";

export type BookingDetail = components["schemas"]["BookingDetail"];
export type BookingListItem = components["schemas"]["BookingListItem"];
export type BookingQuotation = components["schemas"]["BookingQuotation"];
export type BookingUpdate = components["schemas"]["BookingUpdate"];
export type BookingPayment = components["schemas"]["BookingPayment"];
export type BookingTimeProposal = components["schemas"]["BookingTimeProposal"];
export type BookingWorker = components["schemas"]["BookingWorker"];
export type DayAvailability = components["schemas"]["DayAvailability"];
export type ProviderScheduleSettings = components["schemas"]["ProviderScheduleSettings"];
export type BookableService = components["schemas"]["ProviderSearchItem"];

export type BookingViewer = "customer" | "provider";
export type AdminBookingListItem = components["schemas"]["AdminBookingListItem"];
export type AdminBookingView = components["schemas"]["AdminBookingView"];
export type AdminBookingEvent = components["schemas"]["AdminBookingEvent"];

/** Every booking status, in the order of the admin filter. */
export const BOOKING_STATUSES = [
  "requested",
  "confirmed",
  "in_progress",
  "completed",
  "declined",
  "cancelled",
  "expired",
] as const;

/** The six 2-hour slots of a working day, in order (same as the API). */
export const TIME_SLOTS = ["08-10", "10-12", "12-14", "14-16", "16-18", "18-20"] as const;
export type TimeSlot = (typeof TIME_SLOTS)[number];

export function toTimeSlot(slot: string | null | undefined): TimeSlot | null {
  return (TIME_SLOTS as readonly string[]).includes(slot ?? "") ? (slot as TimeSlot) : null;
}

/** A slot for one professional: free, full with confirmed jobs, a day they are away, or already started. */
export type SlotState = "available" | "busy" | "blocked" | "past";

export function toSlotState(state: string): SlotState {
  return state === "available" || state === "busy" || state === "blocked" ? state : "past";
}

/** Most jobs a professional takes in one slot (same as the API). */
export const MAX_SLOT_CAPACITY = 10;

/** Booking dates: today to 60 days ahead (same as the API). */
export const MAX_DAYS_AHEAD = 60;

/** Most photos of one kind on a booking (same as the API). */
export const MAX_PHOTOS_PER_KIND = 5;

/** Bookings per page in the lists (same as the API). */
export const BOOKINGS_PAGE_SIZE = 20;

export const PAYMENT_METHODS = ["cash", "upi", "bank_transfer", "other"] as const;
export type PaymentMethod = (typeof PAYMENT_METHODS)[number];
