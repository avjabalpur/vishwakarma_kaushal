import { Wrench, type LucideIcon } from "lucide-react";
import { TRADES } from "../data/trades";

/** The icon for a trade slug (the catalog has no icons of its own yet). */
export function tradeIcon(slug: string): LucideIcon {
  return TRADES.find((trade) => trade.slug === slug)?.icon ?? Wrench;
}
