import type { ProviderSummary } from "../types/provider-summary";

/**
 * DEMO DATA: fictional professionals for previewing the design before real providers exist.
 * Every record has isDemo: true and isVerified: false. Never imported by services/api.
 * Shown only when NEXT_PUBLIC_SHOW_DEMO_CONTENT is "true".
 */
export const DEMO_PROVIDERS: readonly ProviderSummary[] = [
  {
    id: "demo-1",
    displayName: "Sample Fabrication Works",
    trade: "welding-fabrication",
    city: "Jaipur",
    experienceYears: 12,
    rating: 4.8,
    ratingCount: 64,
    startingPricePaise: 30000,
    isDemo: true,
    isVerified: false,
  },
  {
    id: "demo-2",
    displayName: "Demo Woodcraft Studio",
    trade: "carpentry",
    city: "Lucknow",
    experienceYears: 9,
    rating: 4.7,
    ratingCount: 41,
    startingPricePaise: 25000,
    isDemo: true,
    isVerified: false,
  },
  {
    id: "demo-3",
    displayName: "Example Electricals",
    trade: "electrical",
    city: "Indore",
    experienceYears: 7,
    rating: 4.6,
    ratingCount: 88,
    startingPricePaise: 20000,
    isDemo: true,
    isVerified: false,
  },
  {
    id: "demo-4",
    displayName: "Sample Builders & Mistri",
    trade: "house-construction",
    city: "Patna",
    experienceYears: 15,
    rating: 4.9,
    ratingCount: 23,
    startingPricePaise: null,
    isDemo: true,
    isVerified: false,
  },
];
