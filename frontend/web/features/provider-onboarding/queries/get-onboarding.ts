import "server-only";
import { getServerApi } from "@/services/api/server-client";
import type { OnboardingState } from "../types/onboarding";

/** The signed-in user's registration progress, or null when the API can't be reached or refuses. */
export async function getOnboardingState(): Promise<OnboardingState | null> {
  const { data } = await (await getServerApi()).GET("/api/v1/me/provider/onboarding");
  return data ?? null;
}
