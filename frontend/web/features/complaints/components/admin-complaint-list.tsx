import { LifeBuoy } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { Card } from "@/components/ui/card";
import { adminBookingPath } from "@/features/bookings";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDateTime } from "@/lib/format-date";
import { formatIndianPhone } from "@/lib/format-phone";
import { getAdminComplaints, type AdminComplaintFilters } from "../queries/get-complaints";
import { COMPLAINT_STATUSES, isComplaintReason } from "../types/complaint";
import { ComplaintResponse } from "./complaint-response";
import { ComplaintStatusBadge } from "./complaint-status-badge";

const PATH = "/admin/complaints";

/** Complaints about bookings, newest first, filtered by status (in the URL), with review and closing. */
export async function AdminComplaintList({ filters }: { filters: AdminComplaintFilters }) {
  const [result, t, tCommon, locale] = await Promise.all([
    getAdminComplaints(filters),
    getTranslations("complaints"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  const chip = (active: boolean) =>
    cn(
      "inline-flex h-9 items-center rounded-full border px-3 text-sm font-medium",
      active
        ? "border-primary bg-primary text-primary-foreground"
        : "border-border bg-surface hover:bg-background",
    );

  return (
    <div className="flex flex-col gap-5">
      <Card className="flex flex-wrap gap-2 p-4">
        {[undefined, ...COMPLAINT_STATUSES].map((value) => (
          <Link
            key={value ?? "all"}
            href={{ pathname: PATH, query: value ? { status: value } : {} }}
            className={chip(filters.status === value)}
            aria-current={filters.status === value ? "true" : undefined}
          >
            {value ? t(`status.${value}`) : tCommon("all")}
          </Link>
        ))}
      </Card>

      {result.items.length === 0 ? (
        <EmptyState icon={<LifeBuoy />} title={t("admin.empty")} />
      ) : (
        <ul className="flex flex-col gap-3">
          {result.items.map((item) => (
            <li key={item.id}>
              <Card className="flex flex-col gap-3 p-4">
                <div className="flex flex-wrap items-center gap-2 text-sm">
                  <ComplaintStatusBadge status={item.status} />
                  <span className="font-semibold">
                    {t(`reasons.${isComplaintReason(item.reason) ? item.reason : "other"}`)}
                  </span>
                  <span className="text-muted-foreground">{formatDateTime(item.createdAt, locale)}</span>
                </div>
                <p className="text-sm">
                  <Link
                    href={adminBookingPath(item.bookingId)}
                    className="font-mono font-semibold text-primary underline"
                  >
                    {item.bookingCode}
                  </Link>
                  {" · "}
                  {locale === "hi" ? item.serviceNameHi : item.serviceNameEn}
                </p>
                <dl className="grid gap-1 text-sm sm:grid-cols-2">
                  <div>
                    <dt className="text-muted-foreground">{t("admin.customer")}</dt>
                    <dd>
                      {item.customerName ?? "—"} · {formatIndianPhone(item.customerPhone)}
                    </dd>
                  </div>
                  <div>
                    <dt className="text-muted-foreground">{t("admin.professional")}</dt>
                    <dd>
                      {item.providerName ?? "—"} · {formatIndianPhone(item.providerPhone)}
                    </dd>
                  </div>
                </dl>
                <p className="whitespace-pre-line">{item.description}</p>
                {item.assignedToName && item.status === "in_review" && (
                  <p className="text-sm text-muted-foreground">
                    {t("admin.assigned", { name: item.assignedToName })}
                  </p>
                )}
                {item.resolutionNote && (
                  <div className="rounded-(--radius-control) bg-background p-3 text-sm">
                    <p className="whitespace-pre-line">{item.resolutionNote}</p>
                    {item.resolvedByName && (
                      <p className="mt-1 text-muted-foreground">
                        {t("admin.closedBy", {
                          name: item.resolvedByName,
                          date: formatDateTime(item.resolvedAt, locale),
                        })}
                      </p>
                    )}
                  </div>
                )}
                {(item.status === "open" || item.status === "in_review") && (
                  <ComplaintResponse complaintId={item.id} status={item.status} />
                )}
              </Card>
            </li>
          ))}
        </ul>
      )}

      <Pagination
        page={result.page}
        pageSize={result.pageSize}
        totalCount={result.totalCount}
        pathname={PATH}
        query={filters.status ? { status: filters.status } : {}}
      />
    </div>
  );
}
