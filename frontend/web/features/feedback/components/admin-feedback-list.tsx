import { MessageSquareText } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDateTime } from "@/lib/format-date";
import { hasNextPage } from "@/lib/paging";
import { keepListQuery } from "@/lib/list-query";
import { ListToolbar } from "@/components/shared/list-toolbar";
import { getSortOptions } from "@/lib/sort-options";
import { loadAdminFeedback } from "../actions/load-feedback";
import { getAdminFeedback, type AdminFeedbackFilters } from "../queries/get-feedback";
import { FEEDBACK_KINDS, FEEDBACK_STATUSES, isFeedbackKind, isFeedbackStatus } from "../types/feedback";
import { FeedbackReply } from "./feedback-reply";
import { FeedbackResponse } from "./feedback-response";
import { FeedbackStatusBadge } from "./feedback-status-badge";
import type { AdminFeedback } from "../types/feedback";

const PATH = "/admin/feedback";

/** Feedback about the platform, newest first, filtered by status and kind (in the URL), with status and answer. */
export async function AdminFeedbackList({ filters }: { filters: AdminFeedbackFilters }) {
  const [result, sortOptions, t, tCommon] = await Promise.all([
    getAdminFeedback(filters),
    getSortOptions("feedback"),
    getTranslations("feedback"),
    getTranslations("common"),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  const query = { ...keepListQuery(filters), status: filters.status, kind: filters.kind };
  const chip = (active: boolean) =>
    cn(
      "inline-flex h-9 pointer-coarse:h-11 items-center rounded-full border px-3 text-sm font-medium",
      active
        ? "border-primary bg-primary text-primary-foreground"
        : "border-border bg-surface hover:bg-background",
    );
  const filterRow = (
    label: string,
    key: "status" | "kind",
    values: readonly string[],
    text: (v: string) => string,
  ) => (
    <div className="flex flex-col gap-2 sm:flex-row sm:items-center">
      <span className="text-sm font-medium sm:w-28">{label}</span>
      <div className="flex flex-wrap gap-2">
        {[undefined, ...values].map((value) => (
          <Link
            key={value ?? "all"}
            href={{ pathname: PATH, query: definedOnly({ ...query, [key]: value }) }}
            className={chip(filters[key] === value)}
            aria-current={filters[key] === value ? "true" : undefined}
          >
            {value ? text(value) : tCommon("all")}
          </Link>
        ))}
      </div>
    </div>
  );

  return (
    <div className="flex flex-col gap-5">
      <Card className="flex flex-col gap-3 p-4">
        {filterRow(t("admin.statusLabel"), "status", FEEDBACK_STATUSES, (v) =>
          t(`status.${v as (typeof FEEDBACK_STATUSES)[number]}`),
        )}
        {filterRow(t("admin.kindLabel"), "kind", FEEDBACK_KINDS, (v) =>
          t(`kind.${v as (typeof FEEDBACK_KINDS)[number]}.label`),
        )}
      </Card>
      <Card className="p-4">
        <ListToolbar
          pathname={PATH}
          keep={{ status: filters.status, kind: filters.kind }}
          initial={filters}
          sortOptions={sortOptions}
          searchHint={tCommon("searchHints.feedback")}
        />
      </Card>

      {result.items.length === 0 ? (
        <EmptyState icon={<MessageSquareText />} title={t("admin.empty")} />
      ) : (
        <InfiniteList
          key={JSON.stringify(filters)}
          className="flex flex-col gap-3"
          hasMore={hasNextPage(result)}
          loadMore={loadAdminFeedback.bind(null, filters)}
        >
          <AdminFeedbackItems items={result.items} />
        </InfiniteList>
      )}
    </div>
  );
}

function definedOnly(query: Record<string, string | undefined>): Record<string, string> {
  return Object.fromEntries(Object.entries(query).filter(([, v]) => v !== undefined)) as Record<
    string,
    string
  >;
}

/** One page of feedback, as list items: the first page and each page loaded on scroll. */
export async function AdminFeedbackItems({ items }: { items: AdminFeedback[] }) {
  const [t, locale] = await Promise.all([getTranslations("feedback"), getLocale()]);
  return items.map((item) => (
    <li key={item.id}>
      <Card className="flex flex-col gap-3 p-4">
        <div className="flex flex-wrap items-center gap-2 text-sm">
          <FeedbackStatusBadge status={item.status} />
          <Badge variant={item.kind === "complaint" ? "danger" : "neutral"}>
            {t(`kind.${isFeedbackKind(item.kind) ? item.kind : "feedback"}.label`)}
          </Badge>
          <Badge>
            {t(`admin.source.${item.source === "provider_panel" ? "provider_panel" : "website"}`)}
          </Badge>
          <span className="text-muted-foreground">{formatDateTime(item.createdAt, locale)}</span>
        </div>
        <p className="text-sm text-muted-foreground">
          {t("admin.from", { name: item.userName ?? t("admin.unnamed"), phone: item.userPhone })}
        </p>
        <p className="whitespace-pre-line">{item.message}</p>
        {item.adminReply && (
          <FeedbackReply
            reply={item.adminReply}
            meta={t("admin.repliedBy", {
              name: item.repliedByName ?? "—",
              date: formatDateTime(item.repliedAt, locale),
            })}
          />
        )}
        <FeedbackResponse
          feedbackId={item.id}
          status={isFeedbackStatus(item.status) ? item.status : "open"}
          hasReply={item.adminReply !== null}
        />
      </Card>
    </li>
  ));
}
