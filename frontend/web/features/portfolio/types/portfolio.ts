import type { components } from "@/services/api/schema";

export type PortfolioProject = components["schemas"]["PortfolioProject"];
export type PortfolioPhoto = components["schemas"]["PortfolioPhoto"];
export type PublicProviderProfile = components["schemas"]["PublicProviderProfile"];
export type PublicProviderService = components["schemas"]["PublicProviderService"];

/** Same limits as the API. */
export const MAX_PROJECTS = 20;
export const MAX_PHOTOS_PER_PROJECT = 6;
export const MIN_YEAR = 1950;
