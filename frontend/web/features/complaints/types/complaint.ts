import type { components } from "@/services/api/schema";

export type BookingComplaint = components["schemas"]["BookingComplaint"];
export type AdminComplaint = components["schemas"]["AdminComplaint"];

export const COMPLAINT_REASONS = [
  "no_show",
  "poor_quality",
  "overcharging",
  "behaviour",
  "safety",
  "other",
] as const;
export type ComplaintReason = (typeof COMPLAINT_REASONS)[number];

export const COMPLAINT_STATUSES = ["open", "in_review", "resolved", "rejected"] as const;
export type ComplaintStatus = (typeof COMPLAINT_STATUSES)[number];

export const MAX_DESCRIPTION_LENGTH = 2000;
export const MAX_NOTE_LENGTH = 1000;

export function isComplaintReason(value: string): value is ComplaintReason {
  return (COMPLAINT_REASONS as readonly string[]).includes(value);
}

export function isComplaintStatus(value: string): value is ComplaintStatus {
  return (COMPLAINT_STATUSES as readonly string[]).includes(value);
}
