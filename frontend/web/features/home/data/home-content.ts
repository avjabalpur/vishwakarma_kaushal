import {
  BadgeCheck,
  ClipboardCheck,
  HandCoins,
  Languages,
  PhoneCall,
  Search,
  ShieldCheck,
  Users,
} from "lucide-react";
import type { IconListItem } from "../types/home-section";

/** "How it works" steps, in order. Text comes from features/home/i18n (howItWorks.steps.<key>). */
export const HOW_IT_WORKS_STEPS: readonly IconListItem<"search" | "compare" | "book">[] = [
  { key: "search", icon: Search },
  { key: "compare", icon: ClipboardCheck },
  { key: "book", icon: PhoneCall },
];

/** "Why Vishwakarma Kaushal" points. Text comes from features/home/i18n (whyUs.points.<key>). */
export const VALUE_POINTS: readonly IconListItem<"verified" | "community" | "fairPrice" | "language">[] = [
  { key: "verified", icon: ShieldCheck },
  { key: "community", icon: Users },
  { key: "fairPrice", icon: HandCoins },
  { key: "language", icon: Languages },
];

export const PROVIDER_BENEFITS: readonly IconListItem<"customers" | "profile" | "free">[] = [
  { key: "customers", icon: Users },
  { key: "profile", icon: BadgeCheck },
  { key: "free", icon: HandCoins },
];
