import { ArrowRightLeft } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDateTime } from "@/lib/format-date";
import { formatIndianPhone } from "@/lib/format-phone";
import { isTeamSizeBand } from "@/lib/team-size";
import { getAccountTypeRequests } from "../queries/admin-queries";
import type { AdminAccountTypeRequest } from "../types/admin";
import { AccountTypeRequestDecision } from "./account-type-request-decision";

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
 * Approved professionals' requests to switch between individual and business: waiting ones (oldest first) with
 * approve / reject, and answered or withdrawn ones as history.
 */
export async function AccountTypeRequestsList({ status, page }: { status?: string; page?: number }) {
  const active = toFilter(status);
  const [result, t, tCommon, locale] = await Promise.all([
    getAccountTypeRequests({ status: active === "pending" ? undefined : active, page }),
    getTranslations("admin.accountTypeRequests"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  const describe = (type: string, name: string | null | undefined, band: string | null | undefined) =>
    type === "business"
      ? t("business", {
          name: name ?? "—",
          size: isTeamSizeBand(band) ? tCommon(`teamSize.${band}`) : "—",
        })
      : t("individual");

  return (
    <div className="flex flex-col gap-5">
      <nav aria-label={t("filterLabel")} className="flex flex-wrap gap-2">
        {FILTERS.map((filter) => (
          <Link
            key={filter}
            href={{
              pathname: "/admin/account-type-requests",
              query: filter === "pending" ? {} : { status: filter },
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

      {result.items.length === 0 ? (
        <EmptyState icon={<ArrowRightLeft />} title={t("empty")} />
      ) : (
        <ul className="flex flex-col gap-3">
          {result.items.map((item: AdminAccountTypeRequest) => {
            const itemStatus = toFilter(item.status);
            return (
              <li key={item.id}>
                <Card className="flex flex-col gap-3 p-4">
                  <div className="flex flex-wrap items-start justify-between gap-2">
                    <div className="flex min-w-0 flex-col">
                      <Link
                        href={`/admin/providers/${item.providerId}`}
                        className="truncate font-semibold text-primary hover:underline"
                      >
                        {item.providerName || "—"}
                      </Link>
                      <span className="text-sm text-muted-foreground">
                        {formatIndianPhone(item.phone)} · {formatDateTime(item.createdAt, locale)}
                      </span>
                    </div>
                    <Badge variant={STATUS_BADGE[itemStatus]}>{t(`filters.${itemStatus}`)}</Badge>
                  </div>
                  <dl className="grid gap-2 text-sm sm:grid-cols-2">
                    <div>
                      <dt className="text-muted-foreground">{t("now")}</dt>
                      <dd>
                        {describe(item.currentType, item.currentBusinessName, item.currentTeamSizeBand)}
                      </dd>
                    </div>
                    <div>
                      <dt className="text-muted-foreground">{t("requested")}</dt>
                      <dd className="font-medium">
                        {describe(item.requestedType, item.businessName, item.teamSizeBand)}
                      </dd>
                    </div>
                  </dl>
                  {item.requestedType === "business" && (
                    <p className="text-sm text-muted-foreground">{t("termsAccepted")}</p>
                  )}
                  {item.note && <p className="text-sm whitespace-pre-line">“{item.note}”</p>}
                  {item.status === "pending" ? (
                    <AccountTypeRequestDecision requestId={item.id} />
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
          })}
        </ul>
      )}
      <Pagination
        page={Number(result.page)}
        pageSize={Number(result.pageSize)}
        totalCount={Number(result.totalCount)}
        pathname="/admin/account-type-requests"
        query={{ status: active === "pending" ? undefined : active }}
      />
    </div>
  );
}
