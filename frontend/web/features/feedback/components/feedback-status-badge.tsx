import { useTranslations } from "next-intl";
import { Badge } from "@/components/ui/badge";
import { isFeedbackStatus, type FeedbackStatus } from "../types/feedback";

const VARIANTS = {
  open: "neutral",
  in_review: "accent",
  resolved: "success",
  closed: "neutral",
} as const satisfies Record<FeedbackStatus, "neutral" | "accent" | "success">;

export function FeedbackStatusBadge({ status }: { status: string }) {
  const t = useTranslations("feedback.status");
  const known = isFeedbackStatus(status) ? status : "open";
  return <Badge variant={VARIANTS[known]}>{t(known)}</Badge>;
}
