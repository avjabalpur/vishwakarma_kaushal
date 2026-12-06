/** Badge colour for a professional's status. */
export function providerStatusVariant(status: string): "neutral" | "accent" | "success" | "danger" {
  if (status === "approved") return "success";
  if (status === "suspended" || status === "deactivated") return "danger";
  if (status === "onboarding") return "accent";
  return "neutral";
}

export const PROVIDER_STATUSES = ["onboarding", "approved", "suspended", "deactivated"] as const;
export const FOLLOW_UPS = ["fee_pending", "kit_pending"] as const;
