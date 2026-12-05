"use client";

import { useRouter } from "@/i18n/navigation";
import { nextStep, ONBOARDING_PATH } from "../lib/steps";
import type { OnboardingStep } from "../types/onboarding";

/** After a step is saved, moves the provider on to the following step. */
export function useGoToNextStep(step: OnboardingStep) {
  const router = useRouter();
  return () => router.push({ pathname: ONBOARDING_PATH, query: { step: nextStep(step) } });
}
