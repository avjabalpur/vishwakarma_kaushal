import { LifeBuoy } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { Card } from "@/components/ui/card";
import { formatDateTime } from "@/lib/format-date";
import { getBookingComplaints } from "../queries/get-complaints";
import { isComplaintReason } from "../types/complaint";
import { ComplaintForm } from "./complaint-form";
import { ComplaintStatusBadge } from "./complaint-status-badge";

/**
 * On the customer's booking page once the professional has accepted: report a problem to our team and follow the
 * answer. One open complaint at a time.
 */
export async function BookingComplaints({ bookingId }: { bookingId: string }) {
  const [complaints, t, locale] = await Promise.all([
    getBookingComplaints(bookingId),
    getTranslations("complaints"),
    getLocale(),
  ]);
  if (complaints === null) return null;
  const hasOpen = complaints.some((c) => c.status === "open" || c.status === "in_review");

  return (
    <Card className="flex flex-col gap-4 p-5 sm:p-6">
      <div className="flex items-start gap-3">
        <span className="flex size-10 shrink-0 items-center justify-center rounded-full bg-background text-primary">
          <LifeBuoy className="size-5" aria-hidden="true" />
        </span>
        <div>
          <h2 className="text-lg font-bold">{t("title")}</h2>
          <p className="text-sm text-muted-foreground">{t("help")}</p>
        </div>
      </div>

      {complaints.length > 0 && (
        <ul className="flex flex-col gap-3">
          {complaints.map((complaint) => (
            <li
              key={complaint.id}
              className="flex flex-col gap-2 rounded-lg border border-border p-4 text-sm"
            >
              <div className="flex flex-wrap items-center gap-2">
                <ComplaintStatusBadge status={complaint.status} />
                <span className="font-medium">
                  {t(`reasons.${isComplaintReason(complaint.reason) ? complaint.reason : "other"}`)}
                </span>
                <span className="text-muted-foreground">{formatDateTime(complaint.createdAt, locale)}</span>
              </div>
              <p className="whitespace-pre-line">{complaint.description}</p>
              {complaint.resolutionNote && (
                <div className="rounded-(--radius-control) bg-background p-3">
                  <p className="font-medium">{t("answer")}</p>
                  <p className="whitespace-pre-line">{complaint.resolutionNote}</p>
                </div>
              )}
            </li>
          ))}
        </ul>
      )}

      {hasOpen ? (
        <p className="text-sm text-muted-foreground">{t("openNote")}</p>
      ) : (
        <ComplaintForm bookingId={bookingId} />
      )}
    </Card>
  );
}
