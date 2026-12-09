import type { ReactNode } from "react";
import { StarRating } from "./star-rating";

/** One review: stars with their meaning, the comment, and a line about who wrote it and when. */
export function ReviewCard({
  rating,
  meaning,
  comment,
  byline,
  note,
}: {
  rating: number;
  meaning: string;
  comment?: string | null;
  byline?: string;
  note?: ReactNode;
}) {
  return (
    <div className="flex flex-col gap-1.5">
      <div className="flex flex-wrap items-center gap-2">
        <StarRating rating={rating} />
        <span className="text-sm font-semibold">{meaning}</span>
      </div>
      {comment && <p className="whitespace-pre-line">{comment}</p>}
      {byline && <p className="text-sm text-muted-foreground">{byline}</p>}
      {note}
    </div>
  );
}
