import type { components } from "@/services/api/schema";

export type MyFeedback = components["schemas"]["MyFeedback"];
export type AdminFeedback = components["schemas"]["AdminFeedback"];

/** General feedback, a suggestion to improve the platform, or a complaint about it (same as the API). */
export const FEEDBACK_KINDS = ["feedback", "suggestion", "complaint"] as const;
export type FeedbackKind = (typeof FEEDBACK_KINDS)[number];

export const FEEDBACK_STATUSES = ["open", "in_review", "resolved", "closed"] as const;
export type FeedbackStatus = (typeof FEEDBACK_STATUSES)[number];

/** Where it was sent from, so answers link back there. */
export type FeedbackSource = "website" | "provider_panel";

/** Longest message and reply (same as the API). */
export const MAX_MESSAGE_LENGTH = 2000;
export const MAX_REPLY_LENGTH = 2000;

export type FeedbackPage<T> = { items: T[]; page: number; pageSize: number; totalCount: number };

export const isFeedbackKind = (value: string): value is FeedbackKind =>
  (FEEDBACK_KINDS as readonly string[]).includes(value);

export const isFeedbackStatus = (value: string): value is FeedbackStatus =>
  (FEEDBACK_STATUSES as readonly string[]).includes(value);
