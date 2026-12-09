import { MessageSquareText } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { Card } from "@/components/ui/card";
import { formatDate } from "@/lib/format-date";
import { getProviderReviews } from "../queries/get-reviews";
import type { Rating } from "../types/review";
import { RatingSummary } from "./rating-summary";
import { ReviewCard } from "./review-card";

/**
 * What customers said about a professional: their average and the latest reviews (customers' first names only).
 * Reads at request time: render inside <Suspense>.
 */
export async function ProviderReviews({
  providerId,
  ratingAvg,
  ratingCount,
}: {
  providerId: string;
  ratingAvg: number | string;
  ratingCount: number | string;
}) {
  const [t, locale, reviews] = await Promise.all([
    getTranslations("reviews"),
    getLocale(),
    getProviderReviews(providerId),
  ]);
  const items = reviews?.items ?? [];

  return (
    <Card className="flex flex-col gap-4 p-5">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h2 className="flex items-center gap-2 font-semibold">
          <MessageSquareText className="size-5 text-primary" aria-hidden="true" />
          {t("provider.title")}
        </h2>
        <RatingSummary avg={ratingAvg} count={ratingCount} />
      </div>
      {items.length === 0 ? (
        <p className="text-sm text-muted-foreground">{t("provider.empty")}</p>
      ) : (
        <ul className="flex flex-col divide-y divide-border">
          {items.map((review) => (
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
          ))}
        </ul>
      )}
      {reviews && reviews.totalCount > items.length && (
        <p className="text-sm text-muted-foreground">
          {t("provider.more", { shown: items.length, total: reviews.totalCount })}
        </p>
      )}
    </Card>
  );
}
