import { CheckCircle2, ChevronRight } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { groupTrades, localizedName, type RegionItem } from "@/features/catalog";
import { getCategories } from "@/features/catalog/server";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { tradeIcon } from "../lib/trade-icons";

/**
 * Every trade and service. With a city, the ones offered there are green; the others stay grey and open a "not in
 * your city yet" page. `query` filters by name in either language.
 */
export async function ServiceDirectory({ city, query }: { city: RegionItem | null; query?: string }) {
  const [all, offered, t, locale] = await Promise.all([
    getCategories(),
    city ? getCategories({ regionId: city.id, audience: "customers" }) : Promise.resolve(null),
    getTranslations("services.directory"),
    getLocale(),
  ]);
  const offeredIds = new Set(offered?.map((c) => c.id));
  const isOffered = (id: string) => offered !== null && offeredIds.has(id);

  const needle = query?.trim().toLowerCase();
  const matches = (item: { nameEn: string; nameHi: string }) =>
    !needle || item.nameEn.toLowerCase().includes(needle) || item.nameHi.toLowerCase().includes(needle);
  const trades = groupTrades(all)
    .map((trade) => (matches(trade) ? trade : { ...trade, services: trade.services.filter(matches) }))
    .filter((trade) => matches(trade) || trade.services.length > 0)
    // Available first (green), then the rest (grey); the catalog order is kept within each group.
    .map((trade) => ({ ...trade, services: availableFirst(trade.services, isOffered) }));
  const sortedTrades = availableFirst(trades, isOffered);

  if (sortedTrades.length === 0) return <EmptyState title={t("noMatch", { query: query ?? "" })} />;

  const href = (slug: string) => ({ pathname: `/services/${slug}`, query: city ? { city: city.id } : {} });

  return (
    <div className="flex flex-col gap-4">
      {city && (
        <p className="flex flex-wrap items-center gap-x-4 gap-y-1 text-sm text-muted-foreground">
          <span className="flex items-center gap-1.5">
            <span className="size-3 rounded-full bg-success" aria-hidden="true" />
            {t("legendAvailable", { city: localizedName(city, locale) })}
          </span>
          <span className="flex items-center gap-1.5">
            <span className="size-3 rounded-full bg-border" aria-hidden="true" />
            {t("legendSoon")}
          </span>
        </p>
      )}
      <ul className="grid gap-4 md:grid-cols-2 xl:grid-cols-3">
        {sortedTrades.map((trade) => {
          const Icon = tradeIcon(trade.slug);
          const tradeOffered = isOffered(trade.id);
          return (
            <li
              key={trade.id}
              className="flex flex-col gap-3 rounded-(--radius-card) border border-border bg-surface p-4 shadow-(--shadow-card)"
            >
              <Link href={href(trade.slug)} className="group flex min-h-11 items-center gap-3 rounded-lg">
                <span
                  className={cn(
                    "grid size-10 shrink-0 place-items-center rounded-xl",
                    tradeOffered ? "bg-success-soft text-success" : "bg-accent-soft text-navy-900",
                  )}
                >
                  <Icon className="size-5" aria-hidden="true" />
                </span>
                <span className="flex-1 font-semibold group-hover:text-primary">
                  {localizedName(trade, locale)}
                </span>
                <ChevronRight className="size-4 text-muted-foreground" aria-hidden="true" />
              </Link>
              <ul className="flex flex-wrap gap-2">
                {trade.services.map((service) => {
                  const available = isOffered(service.id);
                  return (
                    <li key={service.id}>
                      <Link
                        href={href(service.slug)}
                        className={cn(
                          "inline-flex min-h-9 items-center gap-1 rounded-full border px-3 py-1 text-sm transition-colors focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none",
                          available
                            ? "border-success/40 bg-success-soft font-medium text-success hover:border-success"
                            : "border-border bg-background text-muted-foreground hover:border-primary hover:text-foreground",
                        )}
                      >
                        {available && <CheckCircle2 className="size-3.5" aria-hidden="true" />}
                        {localizedName(service, locale)}
                        {city && !available && <span className="sr-only">{t("soonSr")}</span>}
                      </Link>
                    </li>
                  );
                })}
              </ul>
            </li>
          );
        })}
      </ul>
    </div>
  );
}

/** Items offered in the city first; a stable sort, so each group keeps the catalog order. */
function availableFirst<T extends { id: string }>(items: T[], isOffered: (id: string) => boolean): T[] {
  return items.toSorted((a, b) => Number(isOffered(b.id)) - Number(isOffered(a.id)));
}
