import { Star } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { Card } from "@/components/ui/card";
import { formatDate } from "@/lib/format-date";
import type { BookingReview, BookingReviewState, Rating, ReviewAuthor } from "../types/review";
import { ReviewCard } from "./review-card";
import { ReviewForm } from "./review-form";

/**
 * Ratings on a completed booking for one side (viewer): the form while they can still rate, what they wrote, and what
 * the other side wrote about them. Render only for completed bookings.
 */
export async function BookingReviews({
  bookingId,
  viewer,
  state,
  counterpartName,
}: {
  bookingId: string;
  viewer: ReviewAuthor;
  state: BookingReviewState;
  counterpartName: string | null | undefined;
}) {
  const [t, locale] = await Promise.all([getTranslations("reviews"), getLocale()]);
  const isCustomer = viewer === "customer";
  const meaning = (review: BookingReview) => t(`meaning.${toRating(review.rating)}`);

  return (
    <Card className="flex flex-col gap-4 p-5">
      <h2 className="flex items-center gap-2 font-semibold">
        <Star className="size-5 text-primary" aria-hidden="true" />
        {t("booking.title")}
      </h2>

      {state.canReview && (
        <div className="flex flex-col gap-3 rounded-(--radius-card) border border-accent/60 bg-accent-soft p-4">
          <p className="font-semibold">
            {isCustomer
              ? counterpartName
                ? t("booking.rateProvider", { name: counterpartName })
                : t("booking.rateProviderNoName")
              : counterpartName
                ? t("booking.rateCustomer", { name: counterpartName })
                : t("booking.rateCustomerNoName")}
          </p>
          {state.openUntil && (
            <p className="text-sm text-muted-foreground">
              {t("booking.openUntil", { date: formatDate(state.openUntil, locale) })}
            </p>
          )}
          <ReviewForm
            bookingId={bookingId}
            commentHint={isCustomer ? t("booking.customerHint") : t("booking.providerHint")}
          />
        </div>
      )}

      {state.mine && (
        <section className="flex flex-col gap-1.5">
          <h3 className="text-sm font-medium text-muted-foreground">{t("booking.mine")}</h3>
          <ReviewCard
            rating={Number(state.mine.rating)}
            meaning={meaning(state.mine)}
            comment={state.mine.comment}
            byline={formatDate(state.mine.createdAt, locale)}
            note={
              state.mine.status === "hidden" ? (
                <p className="text-sm text-danger-strong">{t("booking.hidden")}</p>
              ) : undefined
            }
          />
        </section>
      )}

      {!state.mine && !state.canReview && (
        <p className="text-sm text-muted-foreground">{t("booking.closed")}</p>
      )}

      <section className="flex flex-col gap-1.5 border-t border-border pt-4">
        <h3 className="text-sm font-medium text-muted-foreground">
          {isCustomer ? t("booking.theirsFromProvider") : t("booking.theirsFromCustomer")}
        </h3>
        {state.theirs ? (
          <ReviewCard
            rating={Number(state.theirs.rating)}
            meaning={meaning(state.theirs)}
            comment={state.theirs.comment}
            byline={formatDate(state.theirs.createdAt, locale)}
          />
        ) : (
          <p className="text-sm text-muted-foreground">
            {isCustomer ? t("booking.waitingProvider") : t("booking.waitingCustomer")}
          </p>
        )}
      </section>
    </Card>
  );
}

function toRating(value: number | string): Rating {
  const n = Math.min(5, Math.max(1, Math.round(Number(value))));
  return n as Rating;
}
