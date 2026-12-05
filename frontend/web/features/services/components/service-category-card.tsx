import { ArrowRight } from "lucide-react";
import { useTranslations } from "next-intl";
import { Link } from "@/i18n/navigation";
import type { Trade } from "../types/trade";

/** One trade tile. The whole card is the link, with a large touch target. */
export function ServiceCategoryCard({ trade }: { trade: Trade }) {
  const t = useTranslations("services.trades");
  const Icon = trade.icon;

  return (
    <Link
      href={{ pathname: "/services", query: { trade: trade.slug } }}
      className="group flex h-full min-h-28 flex-col justify-between gap-3 rounded-(--radius-card) border border-border bg-surface p-4 shadow-(--shadow-card) transition hover:-translate-y-0.5 hover:border-accent sm:p-5"
    >
      <span className="grid size-11 place-items-center rounded-xl bg-accent-soft text-navy-900">
        <Icon className="size-6" aria-hidden="true" />
      </span>
      <span className="flex items-end justify-between gap-2">
        <span className="text-sm leading-snug font-semibold text-foreground sm:text-base">
          {t(trade.slug)}
        </span>
        <ArrowRight
          className="size-4 shrink-0 text-muted-foreground transition group-hover:translate-x-0.5 group-hover:text-primary"
          aria-hidden="true"
        />
      </span>
    </Link>
  );
}
