import type { CategoryItem, RegionItem, TradeWithServices } from "../types/catalog";

type Named = { nameEn: string; nameHi: string };

/** The item's name in the current language (Hindi names fall back to English in the API). */
export function localizedName(item: Named, locale: string): string {
  return locale === "hi" ? item.nameHi : item.nameEn;
}

export function groupTrades(categories: CategoryItem[]): TradeWithServices[] {
  return categories
    .filter((c) => !c.parentId)
    .map((trade) => ({ ...trade, services: categories.filter((c) => c.parentId === trade.id) }));
}

/** Cities only, sorted by name in the current language. */
export function citiesOf(regions: RegionItem[], locale: string): RegionItem[] {
  return regions
    .filter((r) => r.kind === "city")
    .sort((a, b) => localizedName(a, locale).localeCompare(localizedName(b, locale), locale));
}
