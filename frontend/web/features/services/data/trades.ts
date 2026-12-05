import {
  Anvil,
  AppWindow,
  BrickWall,
  CookingPot,
  Droplets,
  Flame,
  Gem,
  Grid3x3,
  Hammer,
  House,
  Landmark,
  Layers,
  PaintRoller,
  Refrigerator,
  Wrench,
  Zap,
} from "lucide-react";
import type { Trade } from "../types/trade";

/**
 * The 16 trades (top-level service categories) from docs/product/service-categories.md.
 * Slugs match the database (catalog.categories). Static product content until the catalog API exists;
 * names come from features/services/i18n.
 */
export const TRADES: readonly Trade[] = [
  { slug: "welding-fabrication", icon: Flame, popular: true },
  { slug: "carpentry", icon: Hammer, popular: true },
  { slug: "electrical", icon: Zap, popular: true },
  { slug: "plumbing", icon: Wrench, popular: true },
  { slug: "tiles-flooring", icon: Grid3x3, popular: true },
  { slug: "masonry", icon: BrickWall, popular: true },
  { slug: "house-construction", icon: House, popular: true },
  { slug: "painting", icon: PaintRoller, popular: true },
  { slug: "waterproofing", icon: Droplets, popular: false },
  { slug: "pop-false-ceiling", icon: Layers, popular: false },
  { slug: "aluminium-glass", icon: AppWindow, popular: false },
  { slug: "blacksmith", icon: Anvil, popular: false },
  { slug: "stone-sculpture", icon: Landmark, popular: false },
  { slug: "metal-utensils", icon: CookingPot, popular: false },
  { slug: "jewellery", icon: Gem, popular: false },
  { slug: "appliance-repair", icon: Refrigerator, popular: false },
];
