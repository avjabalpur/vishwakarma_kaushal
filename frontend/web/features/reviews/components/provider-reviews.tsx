import { MessageSquareText } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { InfiniteList } from "@/components/shared/infinite-list";
import { ListToolbar } from "@/components/shared/list-toolbar";
import { Card } from "@/components/ui/card";
import { formatDate } from "@/lib/format-date";
import type { ListParams } from "@/lib/list-query";
import { hasNextPage } from "@/lib/paging";
import { getSortOptions } from "@/lib/sort-options";
import { loadProviderReviews } from "../actions/load-provider-reviews";
import { getProviderReviews } from "../queries/get-reviews";
import type { ProviderReview, Rating } from "../types/review";
import { RatingSummary } from "./rating-summary";
import { ReviewCard } from "./review-card";

/**
 * What customers said about a professional: their average and the reviews (customers' first names only), newest first
 * unless sorted (in the URL); more load on scroll. Reads at request time: render inside <Suspense>.
 */
export async function ProviderReviews({
  providerId,
  ratingAvg,
  ratingCount,
  pathname,
  list = {},
}: {
  providerId: string;
  ratingAvg: number | string;
  ratingCount: number | string;
  /** The page to sort on (the profile); leave out for no sort menu. */
  pathname?: string;
  list?: ListParams;
}) {
  const [t, tCommon, reviews, sortOptions] = await Promise.all([
    getTranslations("reviews"),
    getTranslations("common"),
    getProviderReviews(providerId, list),
    getSortOptions("publicReviews"),
  ]);
  const items = reviews?.items ?? [];

  return (
    <Card id="reviews" className="flex flex-col gap-4 p-5">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="flex items-center gap-2 font-semibold">
          <MessageSquareText className="size-5 text-primary" aria-hidden="true" />
          {t("provider.title")}
        </h2>
        <RatingSummary avg={ratingAvg} count={ratingCount} />
      </div>
      {pathname && reviews && reviews.totalCount > 1 && (
        <ListToolbar
          key={JSON.stringify(list)}
          pathname={pathname}
          initial={list}
          sortOptions={sortOptions}
          defaultLabel={tCommon("sort.newest")}
        />
      )}
      {items.length === 0 ? (
        <p className="text-sm text-muted-foreground">{t("provider.empty")}</p>
      ) : (
        <InfiniteList
          key={JSON.stringify(list)}
          className="flex flex-col divide-y divide-border"
          hasMore={reviews ? hasNextPage(reviews) : false}
          loadMore={loadProviderReviews.bind(null, providerId, list)}
        >
          <ProviderReviewItems items={items} />
        </InfiniteList>
      )}
    </Card>
  );
}

/** One page of a professional's public reviews, as list items: the first page and each page loaded on scroll. */
export async function ProviderReviewItems({ items }: { items: ProviderReview[] }) {
  const [t, locale] = await Promise.all([getTranslations("reviews"), getLocale()]);
  return items.map((review) => (
    <li key={review.id} className="py-3 first:pt-0 last:pb-0">
      <ReviewCard
        rating={Number(review.rating)}
        meaning={t(`meaning.${Math.min(5, Math.max(1, Number(review.rating))) as Rating}`)}
        comment={review.comment}
        byline={t("provider.byline", {
          name: review.reviewerName ?? t("provider.anonymous"),
          service: locale === "hi" ? review.serviceNameHi : review.serviceNameEn,
          date: formatDate(review.createdAt, locale),
        })}
      />
    </li>
  ));
}
