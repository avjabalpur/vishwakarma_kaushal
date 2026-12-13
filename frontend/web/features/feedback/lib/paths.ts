import type { FeedbackSource } from "../types/feedback";

/** Where people send feedback and read the answers: the website account area and the professional panel. */
export const FEEDBACK_PATHS: Record<FeedbackSource, string> = {
  website: "/account/feedback",
  provider_panel: "/provider/feedback",
};

export const feedbackPath = (source: unknown): string =>
  source === "provider_panel" ? FEEDBACK_PATHS.provider_panel : FEEDBACK_PATHS.website;
