"use client";

import { Star } from "lucide-react";
import { useTranslations } from "next-intl";
import { useId } from "react";
import { cn } from "@/lib/cn";
import { RATINGS, type Rating } from "../types/review";

/**
 * Choose 1 (not happy) to 5 (very happy). Native radio buttons drawn as large stars, so arrow keys and screen readers
 * work as usual; the meaning of the chosen value is shown underneath.
 */
export function RatingInput({
  value,
  onChange,
}: {
  value: Rating | null;
  onChange: (value: Rating) => void;
}) {
  const t = useTranslations("reviews");
  const name = useId();
  const hintId = `${name}-hint`;
  return (
    <fieldset className="flex flex-col gap-2" aria-describedby={hintId}>
      <legend className="text-sm font-medium">
        {t("input.legend")}
        <span className="text-danger-strong" aria-hidden="true">
          {" "}
          *
        </span>
      </legend>
      <p id={hintId} className="text-sm text-muted-foreground">
        {t("input.hint")}
      </p>
      <div className="flex gap-1">
        {RATINGS.map((n) => (
          <label
            key={n}
            className="flex size-12 cursor-pointer items-center justify-center rounded-(--radius-control) hover:bg-accent-soft has-focus-visible:ring-2 has-focus-visible:ring-ring"
          >
            <input
              type="radio"
              name={name}
              value={n}
              checked={value === n}
              onChange={() => onChange(n)}
              className="sr-only"
              aria-label={t("input.star", { rating: n, meaning: t(`meaning.${n}`) })}
            />
            <Star
              aria-hidden="true"
              className={cn(
                "size-8 transition-colors",
                value !== null && n <= value
                  ? "fill-accent text-accent"
                  : "fill-transparent text-muted-foreground",
              )}
            />
          </label>
        ))}
      </div>
      <p className="min-h-5 text-sm font-semibold" aria-live="polite">
        {value !== null ? t(`meaning.${value}`) : ""}
      </p>
    </fieldset>
  );
}
