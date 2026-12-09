export const CUSTOMER_ONBOARDING_STEPS = ["about", "address", "done"] as const;
export type CustomerOnboardingStep = (typeof CUSTOMER_ONBOARDING_STEPS)[number];

/** The step to show: "about" until onboarding is saved; afterwards "address" or "done" (anything else: null). */
export function customerStep(
  needsOnboarding: boolean,
  requested: string | undefined,
): CustomerOnboardingStep | null {
  if (needsOnboarding) return "about";
  return requested === "address" || requested === "done" ? requested : null;
}
