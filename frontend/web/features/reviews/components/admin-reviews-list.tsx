import { Star } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDate } from "@/lib/format-date";
import { hasNextPage } from "@/lib/paging";
import { keepListQuery } from "@/lib/list-query";
import { ListToolbar } from "@/components/shared/list-toolbar";
import { getSortOptions } from "@/lib/sort-options";
import { loadAdminReviews } from "../actions/load-admin-reviews";
import { getAdminReviews, type AdminReviewFilters } from "../queries/get-reviews";
import { REVIEW_AUTHORS, REVIEW_STATUSES, type Rating } from "../types/review";
import { ReviewCard } from "./review-card";
import { ReviewModeration } from "./review-moderation";
import type { AdminReview } from "../types/review";

const PATH = "/admin/reviews";

/** Reviews in both directions, newest first, filtered by status and author (in the URL), with hide / restore. */
export async function AdminReviewsList({ filters }: { filters: AdminReviewFilters }) {
  const [result, sortOptions, t, tCommon] = await Promise.all([
    getAdminReviews(filters),
    getSortOptions("reviews"),
    getTranslations("reviews"),
    getTranslations("common"),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  const query = { ...keepListQuery(filters), status: filters.status, author: filters.author };
  const chip = (active: boolean) =>
    cn(
      "inline-flex h-9 pointer-coarse:h-11 items-center rounded-full border px-3 text-sm font-medium",
      active
        ? "border-primary bg-primary text-primary-foreground"
        : "border-border bg-surface hover:bg-background",
    );
  const filterRow = (
    label: string,
    key: "status" | "author",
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
        {filterRow(t("admin.statusLabel"), "status", REVIEW_STATUSES, (v) =>
          t(`admin.status.${v as (typeof REVIEW_STATUSES)[number]}`),
        )}
        {filterRow(t("admin.authorLabel"), "author", REVIEW_AUTHORS, (v) =>
          t(`admin.author.${v as (typeof REVIEW_AUTHORS)[number]}`),
        )}
      </Card>
      <Card className="p-4">
        <ListToolbar
          pathname={PATH}
          keep={{ status: filters.status, author: filters.author }}
          initial={filters}
          sortOptions={sortOptions}
          searchHint={tCommon("searchHints.reviews")}
        />
      </Card>

      {result.items.length === 0 ? (
        <EmptyState icon={<Star />} title={t("admin.empty")} />
      ) : (
        <InfiniteList
          key={JSON.stringify(filters)}
          className="flex flex-col gap-3"
          hasMore={hasNextPage(result)}
          loadMore={loadAdminReviews.bind(null, filters)}
        >
          <AdminReviewItems items={result.items} />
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

/** One page of reviews, as list items: the first page and each page loaded on scroll. */
export async function AdminReviewItems({ items }: { items: AdminReview[] }) {
  const [t, locale] = await Promise.all([getTranslations("reviews"), getLocale()]);
  return items.map((review) => {
    const hidden = review.status === "hidden";
    const rating = Math.min(5, Math.max(1, Number(review.rating))) as Rating;
    return (
      <li key={review.id}>
        <Card className="flex flex-col gap-3 p-4">
          <div className="flex flex-wrap items-center gap-2 text-sm">
            <Badge variant={hidden ? "danger" : "success"}>
              {t(`admin.status.${hidden ? "hidden" : "published"}`)}
            </Badge>
            <Badge>{t(`admin.author.${review.author === "provider" ? "provider" : "customer"}`)}</Badge>
            <span className="text-muted-foreground">
              {t("admin.booking", { code: review.bookingCode })} ·{" "}
              {locale === "hi" ? review.serviceNameHi : review.serviceNameEn} ·{" "}
              {formatDate(review.createdAt, locale)}
            </span>
          </div>
          <ReviewCard
            rating={rating}
            meaning={t(`meaning.${rating}`)}
            comment={review.comment ?? undefined}
            byline={t("admin.between", {
              customer: review.customerName ?? t("admin.unnamed"),
              provider: review.providerName ?? t("admin.unnamed"),
            })}
            note={
              hidden ? (
                <p className="text-sm text-danger-strong">
                  {t("admin.hiddenBy", {
                    name: review.hiddenByName ?? "—",
                    date: formatDate(review.hiddenAt, locale),
                    reason: review.hiddenReason ?? "",
                  })}
                </p>
              ) : undefined
            }
          />
          {!review.comment && <p className="text-sm text-muted-foreground">{t("admin.noComment")}</p>}
          <ReviewModeration reviewId={review.id} hidden={hidden} />
        </Card>
      </li>
    );
  });
}
