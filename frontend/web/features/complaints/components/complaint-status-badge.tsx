import { useTranslations } from "next-intl";
import { Badge } from "@/components/ui/badge";
import { isComplaintStatus, type ComplaintStatus } from "../types/complaint";

const VARIANTS = {
  open: "danger",
  in_review: "accent",
  resolved: "success",
  rejected: "neutral",
} as const satisfies Record<ComplaintStatus, "neutral" | "accent" | "success" | "danger">;

export function ComplaintStatusBadge({ status }: { status: string }) {
  const t = useTranslations("complaints.status");
  const known = isComplaintStatus(status) ? status : "open";
  return <Badge variant={VARIANTS[known]}>{t(known)}</Badge>;
}
