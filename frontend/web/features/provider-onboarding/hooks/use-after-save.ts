"use client";

import { useState } from "react";
import type { OnboardingStep } from "../types/onboarding";
import { useGoToNextStep } from "./use-go-to-next-step";

/**
 * What a profile/services form does after saving: in the registration wizard it moves on to the next step,
 * in the professional panel it stays on the page and confirms the save.
 */
export type AfterSave = "nextStep" | "stay";

export function useAfterSave(step: OnboardingStep, afterSave: AfterSave) {
  const goNext = useGoToNextStep(step);
  const [saved, setSaved] = useState(false);
  return {
    saved,
    onSuccess: afterSave === "stay" ? () => setSaved(true) : goNext,
    /** Call when the user edits the form again, so an old "Saved" message disappears. */
    markDirty: () => setSaved(false),
  };
}
