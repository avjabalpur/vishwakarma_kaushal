import { ONBOARDING_STEPS, type OnboardingState, type OnboardingStep } from "../types/onboarding";

export function isOnboardingStep(value: string | undefined): value is OnboardingStep {
  return ONBOARDING_STEPS.includes(value as OnboardingStep);
}

/** Whether a step's data is complete (the review step is never "done" before submitting). */
export function stepDone(state: OnboardingState, step: OnboardingStep): boolean {
  return step === "review" ? false : state.completion[step];
}

/** The step to show: the requested one, otherwise the first incomplete step. */
export function currentStep(state: OnboardingState, requested: string | undefined): OnboardingStep {
  if (isOnboardingStep(requested)) return requested;
  return ONBOARDING_STEPS.find((s) => !stepDone(state, s)) ?? "review";
}

export function nextStep(step: OnboardingStep): OnboardingStep {
  return ONBOARDING_STEPS[Math.min(ONBOARDING_STEPS.indexOf(step) + 1, ONBOARDING_STEPS.length - 1)];
}

export const ONBOARDING_PATH = "/provider/onboarding";

/** Rupees typed by the provider → paise for the API (null when empty). */
export function rupeesToPaise(value: string): number | null {
  const trimmed = value.trim();
  if (!trimmed) return null;
  const rupees = Number(trimmed);
  return Number.isFinite(rupees) && rupees >= 0 ? Math.round(rupees * 100) : Number.NaN;
}

export function paiseToRupees(value: number | string | null | undefined): string {
  if (value === null || value === undefined || value === "") return "";
  return String(Number(value) / 100);
}

export type LockedStatus = "waiting" | "approved" | "rejected";

/** Why the wizard is not shown (application with reviewers, approved, or rejected), or null when editable. */
export function lockedStatus(state: OnboardingState): LockedStatus | null {
  const application = state.application;
  if (application) {
    return application.status === "submitted" || application.status === "under_review" ? "waiting" : null;
  }
  if (state.profile?.status === "approved") return "approved";
  if (state.lastDecidedApplication?.status === "rejected") return "rejected";
  return null;
}
