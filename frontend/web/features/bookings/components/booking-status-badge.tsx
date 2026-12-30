import { useTranslations } from "next-intl";
import { Badge } from "@/components/ui/badge";

const STATUSES = [
  "requested",
  "confirmed",
  "in_progress",
  "completed",
  "declined",
  "cancelled",
  "expired",
] as const;
type Status = (typeof STATUSES)[number];

const VARIANTS: Record<Status, "accent" | "success" | "danger" | "neutral"> = {
  requested: "accent",
  confirmed: "success",
  in_progress: "accent",
  completed: "success",
  declined: "danger",
  cancelled: "neutral",
  expired: "neutral",
};

export function toBookingStatus(status: string): Status {
  return (STATUSES as readonly string[]).includes(status) ? (status as Status) : "requested";
}

/** `timeSuggestedTo`: who is reading, when the professional suggested another time and the customer has not answered. */
export function BookingStatusBadge({
  status,
  timeSuggestedTo,
}: {
  status: string;
  timeSuggestedTo?: "customer" | "provider";
}) {
  const t = useTranslations("bookings");
  const known = toBookingStatus(status);
  return (
    <Badge variant={VARIANTS[known]}>
      {known === "requested" && timeSuggestedTo
        ? t(`statusTimeSuggested.${timeSuggestedTo}`)
        : t(`status.${known}`)}
    </Badge>
  );
}
