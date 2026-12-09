import type { components } from "@/services/api/schema";

export type BookingDetail = components["schemas"]["BookingDetail"];
export type BookingListItem = components["schemas"]["BookingListItem"];
export type BookingQuotation = components["schemas"]["BookingQuotation"];
export type BookableService = components["schemas"]["ProviderSearchItem"];

export type BookingViewer = "customer" | "provider";

export const TIME_SLOTS = ["morning", "afternoon", "evening", "flexible"] as const;
export type TimeSlot = (typeof TIME_SLOTS)[number];

/** Booking dates: today to 60 days ahead (same as the API). */
export const MAX_DAYS_AHEAD = 60;

/** Most photos of one kind on a booking (same as the API). */
export const MAX_PHOTOS_PER_KIND = 5;

/** Bookings per page in the lists (same as the API). */
export const BOOKINGS_PAGE_SIZE = 20;
