/** Badge colour for a verification application status. */
export function applicationStatusVariant(status: string): "neutral" | "accent" | "success" | "danger" {
  if (status === "approved") return "success";
  if (status === "rejected") return "danger";
  if (status === "submitted" || status === "under_review" || status === "changes_requested") return "accent";
  return "neutral";
}
