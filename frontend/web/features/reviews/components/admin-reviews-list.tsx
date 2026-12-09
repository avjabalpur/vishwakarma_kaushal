import { Star } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDate } from "@/lib/format-date";
import { getAdminReviews, type AdminReviewFilters } from "../queries/get-reviews";
import { REVIEW_AUTHORS, REVIEW_STATUSES, type Rating } from "../types/review";
import { ReviewCard } from "./review-card";
import { ReviewModeration } from "./review-moderation";

const PATH = "/admin/reviews";

/** Reviews in both directions, newest first, filtered by status and author (in the URL), with hide / restore. */
export async function AdminReviewsList({ filters }: { filters: AdminReviewFilters }) {
  const [result, t, tCommon, locale] = await Promise.all([
    getAdminReviews(filters),
    getTranslations("reviews"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  const query = { status: filters.status, author: filters.author };
  const chip = (active: boolean) =>
    cn(
      "inline-flex h-9 items-center rounded-full border px-3 text-sm font-medium",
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

      {result.items.length === 0 ? (
        <EmptyState icon={<Star />} title={t("admin.empty")} />
      ) : (
        <ul className="flex flex-col gap-3">
          {result.items.map((review) => {
            const hidden = review.status === "hidden";
            const rating = Math.min(5, Math.max(1, Number(review.rating))) as Rating;
            return (
              <li key={review.id}>
                <Card className="flex flex-col gap-3 p-4">
                  <div className="flex flex-wrap items-center gap-2 text-sm">
                    <Badge variant={hidden ? "danger" : "success"}>
                      {t(`admin.status.${hidden ? "hidden" : "published"}`)}
                    </Badge>
                    <Badge>
                      {t(`admin.author.${review.author === "provider" ? "provider" : "customer"}`)}
                    </Badge>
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
                        <p className="text-sm text-danger">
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
          })}
        </ul>
      )}

      <Pagination
        page={result.page}
        pageSize={result.pageSize}
        totalCount={result.totalCount}
        pathname={PATH}
        query={query}
      />
    </div>
  );
}

function definedOnly(query: Record<string, string | undefined>): Record<string, string> {
  return Object.fromEntries(Object.entries(query).filter(([, v]) => v !== undefined)) as Record<
    string,
    string
  >;
}
