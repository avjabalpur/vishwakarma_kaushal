import { LifeBuoy } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { Card } from "@/components/ui/card";
import { adminBookingPath } from "@/features/bookings";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDateTime } from "@/lib/format-date";
import { formatIndianPhone } from "@/lib/format-phone";
import { hasNextPage } from "@/lib/paging";
import { keepListQuery } from "@/lib/list-query";
import { ListToolbar } from "@/components/shared/list-toolbar";
import { getSortOptions } from "@/lib/sort-options";
import { loadAdminComplaints } from "../actions/load-admin-complaints";
import { getAdminComplaints, type AdminComplaintFilters } from "../queries/get-complaints";
import { COMPLAINT_STATUSES, isComplaintReason } from "../types/complaint";
import { ComplaintResponse } from "./complaint-response";
import { ComplaintStatusBadge } from "./complaint-status-badge";
import type { AdminComplaint } from "../types/complaint";

const PATH = "/admin/complaints";

/** Complaints about bookings, newest first, filtered by status (in the URL), with review and closing. */
export async function AdminComplaintList({ filters }: { filters: AdminComplaintFilters }) {
  const [result, sortOptions, t, tCommon] = await Promise.all([
    getAdminComplaints(filters),
    getSortOptions("complaints"),
    getTranslations("complaints"),
    getTranslations("common"),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  const chip = (active: boolean) =>
    cn(
      "inline-flex h-9 pointer-coarse:h-11 items-center rounded-full border px-3 text-sm font-medium",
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
            href={{
              pathname: PATH,
              query: { ...keepListQuery(filters), ...(value ? { status: value } : {}) },
            }}
            className={chip(filters.status === value)}
            aria-current={filters.status === value ? "true" : undefined}
          >
            {value ? t(`status.${value}`) : tCommon("all")}
          </Link>
        ))}
      </Card>
      <Card className="p-4">
        <ListToolbar
          pathname={PATH}
          keep={{ status: filters.status }}
          initial={filters}
          sortOptions={sortOptions}
          searchHint={tCommon("searchHints.complaints")}
        />
      </Card>

      {result.items.length === 0 ? (
        <EmptyState icon={<LifeBuoy />} title={t("admin.empty")} />
      ) : (
        <InfiniteList
          key={JSON.stringify(filters)}
          className="flex flex-col gap-3"
          hasMore={hasNextPage(result)}
          loadMore={loadAdminComplaints.bind(null, filters)}
        >
          <AdminComplaintItems items={result.items} />
        </InfiniteList>
      )}
    </div>
  );
}

/** One page of complaints, as list items: the first page and each page loaded on scroll. */
export async function AdminComplaintItems({ items }: { items: AdminComplaint[] }) {
  const [t, locale] = await Promise.all([getTranslations("complaints"), getLocale()]);
  return items.map((item) => (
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
            className="tap-area font-mono font-semibold text-primary underline"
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
  ));
}
