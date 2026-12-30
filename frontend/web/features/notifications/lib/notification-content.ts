import { bookingPath } from "@/features/bookings";
import { PROVIDER_PAYMENTS_PATH } from "@/features/commission";
import { feedbackPath } from "@/features/feedback";
import { PROVIDER_PORTFOLIO_PATH } from "@/features/portfolio";
import type { NotificationItem } from "../types/notification";

/** API notification type → translation key under notifications.types. Unknown types get a generic line. */
const MESSAGE_KEYS = {
  "verification.under_review": "verification_under_review",
  "verification.approved": "verification_approved",
  "verification.rejected": "verification_rejected",
  "verification.changes_requested": "verification_changes_requested",
  "provider.joining_fee_received": "provider_joining_fee_received",
  "provider.joining_fee_waived": "provider_joining_fee_waived",
  "provider.welcome_kit_sent": "provider_welcome_kit_sent",
  "provider.suspended": "provider_suspended",
  "provider.reactivated": "provider_reactivated",
  "provider.photo_removed": "provider_photo_removed",
  "provider.portfolio_hidden": "provider_portfolio_hidden",
  "provider.portfolio_restored": "provider_portfolio_restored",
  "provider.account_type_changed": "provider_account_type_changed",
  "provider.visit_fee_moved": "provider_visit_fee_moved",
  "provider.visit_fee_changed": "provider_visit_fee_changed",
  "provider.visit_fee_request_approved": "provider_visit_fee_request_approved",
  "provider.visit_fee_request_rejected": "provider_visit_fee_request_rejected",
  "provider.account_type_request_approved": "provider_account_type_request_approved",
  "provider.account_type_request_rejected": "provider_account_type_request_rejected",
  "booking.requested": "booking_requested",
  "booking.confirmed": "booking_confirmed",
  "booking.declined": "booking_declined",
  "booking.expired": "booking_expired",
  "booking.request_expired": "booking_request_expired",
  "booking.time_proposed": "booking_time_proposed",
  "booking.time_accepted": "booking_time_accepted",
  "booking.time_declined": "booking_time_declined",
  "booking.cancelled_by_customer": "booking_cancelled_by_customer",
  "booking.cancelled_by_provider": "booking_cancelled_by_provider",
  "booking.cancelled_by_admin": "booking_cancelled_by_admin",
  "booking.started": "booking_started",
  "booking.quotation_sent": "booking_quotation_sent",
  "booking.quotation_accepted": "booking_quotation_accepted",
  "booking.quotation_declined": "booking_quotation_declined",
  "booking.completed": "booking_completed",
  "booking.code_replaced": "booking_code_replaced",
  "booking.update_posted": "booking_update_posted",
  "booking.finish_date_changed": "booking_finish_date_changed",
  "booking.payment_recorded": "booking_payment_recorded",
  "booking.payment_confirmed": "booking_payment_confirmed",
  "booking.payment_disputed": "booking_payment_disputed",
  "booking.reviewed_by_customer": "booking_reviewed_by_customer",
  "booking.reviewed_by_provider": "booking_reviewed_by_provider",
  "booking.worker_assigned": "booking_worker_assigned",
  "booking.worker_confirmed": "booking_worker_confirmed",
  "booking.worker_change_requested": "booking_worker_change_requested",
  "booking.start_code_replaced": "booking_start_code_replaced",
  "complaint.updated": "complaint_updated",
  "feedback.replied": "feedback_replied",
  "feedback.status_changed": "feedback_status_changed",
  "commission.payment_due": "commission_payment_due",
  "commission.blocked": "commission_blocked",
  "commission.unblocked": "commission_unblocked",
  "commission.entry_added": "commission_entry_added",
} as const;

/**
 * Booking notifications that go to the professional; every other booking notification goes to the customer, unless
 * its data says viewer "provider" (sent to both sides, such as an admin cancellation).
 */
const FOR_PROVIDER = new Set<string>([
  "booking.requested",
  "booking.request_expired",
  "booking.time_accepted",
  "booking.time_declined",
  "booking.cancelled_by_customer",
  "booking.quotation_accepted",
  "booking.quotation_declined",
  "booking.payment_confirmed",
  "booking.payment_disputed",
  "booking.reviewed_by_customer",
  "booking.worker_confirmed",
  "booking.worker_change_requested",
]);

type KnownType = keyof typeof MESSAGE_KEYS;
export type NotificationMessageKey = (typeof MESSAGE_KEYS)[KnownType] | "generic";

export type NotificationContent = {
  key: NotificationMessageKey;
  reason?: string;
  href?: string;
};

function isKnown(type: string): type is KnownType {
  return Object.hasOwn(MESSAGE_KEYS, type);
}

/** The API sends a type and data; the text is chosen here so it appears in the reader's language. */
export function notificationContent(item: NotificationItem): NotificationContent {
  if (!isKnown(item.type)) return { key: "generic" };

  const data = (item.data ?? {}) as Record<string, unknown>;
  const reason = typeof data.reason === "string" && data.reason.trim() ? data.reason : undefined;
  return { key: MESSAGE_KEYS[item.type], reason, href: hrefFor(item.type, data) };
}

function hrefFor(type: KnownType, data: Record<string, unknown>): string {
  if (type.startsWith("booking.")) {
    const viewer = FOR_PROVIDER.has(type) || data.viewer === "provider" ? "provider" : "customer";
    return typeof data.bookingId === "string"
      ? bookingPath(viewer, data.bookingId)
      : bookingPath(viewer, "").slice(0, -1);
  }
  if (type === "complaint.updated") {
    return typeof data.bookingId === "string"
      ? bookingPath("customer", data.bookingId)
      : "/customer/bookings";
  }
  if (type.startsWith("feedback.")) return feedbackPath(data.source);
  if (type.startsWith("commission.")) return PROVIDER_PAYMENTS_PATH;
  if (type === "provider.photo_removed" || type.startsWith("provider.account_type_"))
    return "/provider/profile";
  if (type.startsWith("provider.portfolio_")) return PROVIDER_PORTFOLIO_PATH;
  if (type.startsWith("provider.visit_fee_")) return "/provider/services";
  if (type.startsWith("provider.joining_fee_")) return "/provider/onboarding";
  if (type.startsWith("provider.") || type === "verification.approved") return "/provider";
  return "/provider/onboarding";
}
