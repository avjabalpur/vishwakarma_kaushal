import { Star } from "lucide-react";
import { useTranslations } from "next-intl";
import { cn } from "@/lib/cn";

/** Five stars for a whole-number rating (1 not happy … 5 very happy), read out as "Rated 4 out of 5". */
export function StarRating({ rating, size = "sm" }: { rating: number; size?: "sm" | "md" }) {
  const t = useTranslations("reviews");
  const value = Math.round(rating);
  return (
    <span className="inline-flex items-center gap-0.5" role="img" aria-label={t("stars", { rating: value })}>
      {[1, 2, 3, 4, 5].map((n) => (
        <Star
          key={n}
          aria-hidden="true"
          className={cn(
            size === "sm" ? "size-4" : "size-5",
            n <= value ? "fill-accent text-accent" : "fill-transparent text-border",
          )}
        />
      ))}
    </span>
  );
}
