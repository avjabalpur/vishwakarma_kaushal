import type { components } from "@/services/api/schema";

export type BookingReviewState = components["schemas"]["BookingReviewState"];
export type BookingReview = components["schemas"]["BookingReview"];
export type ProviderReview = components["schemas"]["ProviderReview"];
export type AdminReview = components["schemas"]["AdminReview"];

/** Who wrote a review: the booking's customer (about the professional) or its professional (about the customer). */
export type ReviewAuthor = "customer" | "provider";
export const REVIEW_AUTHORS = ["customer", "provider"] as const;

export const REVIEW_STATUSES = ["published", "hidden"] as const;
export type ReviewStatus = (typeof REVIEW_STATUSES)[number];

/** 1 means not happy, 5 means very happy (same as the API). */
export const RATINGS = [1, 2, 3, 4, 5] as const;
export type Rating = (typeof RATINGS)[number];

/** Longest comment (same as the API). */
export const MAX_COMMENT_LENGTH = 1000;

/** Longest reason for hiding a review (same as the API). */
export const MAX_HIDE_REASON_LENGTH = 500;

export type ReviewPage<T> = { items: T[]; page: number; pageSize: number; totalCount: number };
