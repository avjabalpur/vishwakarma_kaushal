import type { components } from "@/services/api/schema";

export type OnboardingState = components["schemas"]["OnboardingState"];
export type ProviderProfile = components["schemas"]["ProviderProfileDto"];
export type BusinessFee = components["schemas"]["BusinessFee"];
export type AccountTypeRequest = components["schemas"]["AccountTypeRequestDto"];
export type VisitFeeRequest = components["schemas"]["VisitFeeRequestDto"];
export type ProviderService = components["schemas"]["ProviderServiceDto"];
export type VerificationDocument = components["schemas"]["DocumentDto"];
export type EvidenceType = components["schemas"]["EvidenceTypeDto"];
export type CommunityDetails = components["schemas"]["CommunityDetailsDto"];

export const ONBOARDING_STEPS = ["profile", "services", "community", "documents", "review"] as const;
export type OnboardingStep = (typeof ONBOARDING_STEPS)[number];
