import type { TradeSlug } from "@/features/services";

/** A provider as a card shows it. */
export type ProviderSummary = {
  id: string;
  displayName: string;
  trade: TradeSlug;
  city: string;
  experienceYears: number;
  rating: number;
  ratingCount: number;
  /** Price hint in paise, e.g. per visit. Null when priced on inspection. */
  startingPricePaise: number | null;
  /** Fictional preview data: shows a "Demo profile" badge and never a "Verified" badge. */
  isDemo: boolean;
  isVerified: boolean;
};
