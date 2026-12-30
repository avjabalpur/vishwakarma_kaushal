import { IndianRupee } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDateTime } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import { hasNextPage } from "@/lib/paging";
import { keepListQuery, type ListParams } from "@/lib/list-query";
import { ListToolbar } from "@/components/shared/list-toolbar";
import { getSortOptions } from "@/lib/sort-options";
import { loadVisitFeeRequests } from "../actions/load-admin-lists";
import { getVisitFeeRequests } from "../queries/admin-queries";
import type { AdminVisitFeeRequest } from "../types/admin";
import { RequestDecision } from "./request-decision";

const FILTERS = ["pending", "approved", "rejected", "withdrawn"] as const;
type Filter = (typeof FILTERS)[number];
const STATUS_BADGE = {
  pending: "accent",
  approved: "success",
  rejected: "danger",
  withdrawn: "neutral",
} as const;

function toFilter(value: string | undefined): Filter {
  return FILTERS.includes(value as Filter) ? (value as Filter) : "pending";
}

/**
 * Approved professionals' requests to change their visit charge, with the reason: waiting ones (oldest first) show the
 * charge now beside the one asked for; answered ones show the change and who answered.
 */
export async function VisitFeeRequestsList({ status, list }: { status?: string; list: ListParams }) {
  const active = toFilter(status);
  const apiStatus = active === "pending" ? undefined : active;
  const [result, sortOptions, t, tCommon] = await Promise.all([
    getVisitFeeRequests({ status: apiStatus, ...list }),
    getSortOptions("requests"),
    getTranslations("admin.visitFeeRequests"),
    getTranslations("common"),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  return (
    <div className="flex flex-col gap-5">
      <nav aria-label={t("filterLabel")} className="flex flex-wrap gap-2">
        {FILTERS.map((filter) => (
          <Link
            key={filter}
            href={{
              pathname: "/admin/visit-fee-requests",
              query: { ...keepListQuery(list), ...(filter === "pending" ? {} : { status: filter }) },
            }}
            aria-current={filter === active ? "page" : undefined}
            className={cn(
              "flex h-10 items-center rounded-full border px-4 text-sm font-medium",
              filter === active
                ? "border-primary bg-primary text-primary-foreground"
                : "border-border bg-surface hover:bg-background",
            )}
          >
            {t(`filters.${filter}`)}
          </Link>
        ))}
      </nav>
      <Card className="p-4">
        <ListToolbar
          pathname="/admin/visit-fee-requests"
          keep={{ status: apiStatus }}
          initial={list}
          sortOptions={sortOptions}
          searchHint={tCommon("searchHints.people")}
        />
      </Card>

      {result.items.length === 0 ? (
        <EmptyState icon={<IndianRupee />} title={t("empty")} />
      ) : (
        <InfiniteList
          key={`${active}-${JSON.stringify(list)}`}
          className="flex flex-col gap-3"
          hasMore={hasNextPage(result)}
          loadMore={loadVisitFeeRequests.bind(null, apiStatus, list)}
        >
          <VisitFeeRequestItems items={result.items} />
        </InfiniteList>
      )}
    </div>
  );
}

/** One page of requests, as list items: the first page and each page loaded on scroll. */
export async function VisitFeeRequestItems({ items }: { items: AdminVisitFeeRequest[] }) {
  const [t, locale] = await Promise.all([getTranslations("admin.visitFeeRequests"), getLocale()]);
  const money = (paise: number | string) => formatPaise(Number(paise), locale);
  const describe = (fee: number | string | null | undefined, waiver: number | string | null | undefined) =>
    fee == null
      ? t("free")
      : waiver == null
        ? t("fee", { fee: money(fee) })
        : t("feeWithWaiver", { fee: money(fee), waiver: money(waiver) });
  return items.map((item) => {
    const itemStatus = toFilter(item.status);
    const pending = item.status === "pending";
    return (
      <li key={item.id}>
        <Card className="flex flex-col gap-3 p-4">
          <div className="flex flex-wrap items-start justify-between gap-2">
            <div className="flex min-w-0 flex-col">
              <Link
                href={`/admin/providers/${item.providerId}`}
                className="truncate font-semibold text-primary hover:underline"
              >
                {item.businessName || item.providerName || "—"}
              </Link>
              <span className="text-sm text-muted-foreground">
                {formatIndianPhone(item.phone)} · {formatDateTime(item.createdAt, locale)}
              </span>
            </div>
            <Badge variant={STATUS_BADGE[itemStatus]}>{t(`filters.${itemStatus}`)}</Badge>
          </div>
          <dl className="grid gap-2 text-sm sm:grid-cols-2">
            <div>
              <dt className="text-muted-foreground">{pending ? t("now") : t("before")}</dt>
              <dd>
                {pending
                  ? describe(item.currentVisitFeePaise, item.currentWaivedAbovePaise)
                  : describe(item.fromVisitFeePaise, item.fromWaivedAbovePaise)}
              </dd>
            </div>
            <div>
              <dt className="text-muted-foreground">{t("requested")}</dt>
              <dd className="font-medium">{describe(item.visitFeePaise, item.waivedAbovePaise)}</dd>
            </div>
          </dl>
          <p className="text-sm whitespace-pre-line">
            <span className="text-muted-foreground">{t("reason")}: </span>“{item.reason}”
          </p>
          {pending ? (
            <RequestDecision requestId={item.id} kind="visitFee" />
          ) : (
            item.decidedAt && (
              <p className="text-sm text-muted-foreground">
                {t("decided", {
                  name: item.decidedByName ?? "—",
                  date: formatDateTime(item.decidedAt, locale),
                })}
                {item.decisionReason && ` — ${item.decisionReason}`}
              </p>
            )
          )}
        </Card>
      </li>
    );
  });
}
