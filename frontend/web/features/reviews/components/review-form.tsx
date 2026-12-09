"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { MAX_COMMENT_LENGTH, type Rating } from "../types/review";
import { RatingInput } from "./rating-input";

/** Rate the other side of a completed booking: stars (required) and a short comment (optional). Sent once. */
export function ReviewForm({ bookingId, commentHint }: { bookingId: string; commentHint: string }) {
  const t = useTranslations("reviews.form");
  const { run, pending, error } = useMutation();
  const [rating, setRating] = useState<Rating | null>(null);
  const [comment, setComment] = useState("");

  return (
    <form
      className="flex flex-col gap-4"
      onSubmit={(event) => {
        event.preventDefault();
        if (rating === null) return;
        void run(() =>
          browserApi.POST("/api/v1/bookings/{id}/review", {
            params: { path: { id: bookingId } },
            body: { rating, comment: comment.trim() || null },
          }),
        );
      }}
    >
      <RatingInput value={rating} onChange={setRating} />
      <Textarea
        label={t("comment")}
        hint={commentHint}
        maxLength={MAX_COMMENT_LENGTH}
        rows={3}
        value={comment}
        onChange={(e) => setComment(e.target.value)}
      />
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <Button type="submit" size="lg" loading={pending} disabled={rating === null} className="sm:self-start">
        {t("submit")}
      </Button>
      {rating === null && <p className="text-sm text-muted-foreground">{t("chooseRating")}</p>}
    </form>
  );
}
