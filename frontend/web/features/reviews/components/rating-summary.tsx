import { Star } from "lucide-react";
import { useTranslations } from "next-intl";

/** An average rating with how many ratings it comes from, or "No ratings yet". */
export function RatingSummary({ avg, count }: { avg: number | string; count: number | string }) {
  const t = useTranslations("reviews.summary");
  const total = Number(count);
  if (total === 0) return <span className="text-sm text-muted-foreground">{t("none")}</span>;
  return (
    <span className="inline-flex items-center gap-1 text-sm">
      <Star className="size-4 fill-accent text-accent" aria-hidden="true" />
      <span className="font-semibold">{t("average", { rating: Number(avg).toFixed(1) })}</span>
      <span className="text-muted-foreground">{t("ratings", { count: total })}</span>
    </span>
  );
}
