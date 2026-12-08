import "server-only";
import { groupTrades, type TradeWithServices } from "@/features/catalog";
import { getCategories } from "@/features/catalog/server";
import type { OnboardingState } from "../types/onboarding";

/**
 * The trades and services a professional can choose: those offered in their city, plus the services they already offer
 * (kept when an admin narrows the city). Before a city is chosen, every active service. The API enforces the same rule.
 */
export async function getServiceChoices(state: OnboardingState): Promise<TradeWithServices[]> {
  const regionId = state.profile?.baseRegionId;
  const [all, offered] = await Promise.all([
    getCategories(),
    regionId ? getCategories({ regionId, audience: "providers" }) : Promise.resolve(null),
  ]);
  if (!offered) return groupTrades(all);

  const allowed = new Set([
    ...offered.filter((c) => c.parentId).map((c) => c.id),
    ...state.services.filter((s) => s.isActive).map((s) => s.categoryId),
  ]);
  return groupTrades(all.filter((c) => !c.parentId || allowed.has(c.id))).filter(
    (t) => t.services.length > 0,
  );
}
