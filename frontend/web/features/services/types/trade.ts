import type { LucideIcon } from "lucide-react";
import type enMessages from "../i18n/en.json";

export type TradeSlug = keyof (typeof enMessages)["trades"];

export type Trade = {
  slug: TradeSlug;
  icon: LucideIcon;
  /** Shown first on the homepage. */
  popular: boolean;
};
