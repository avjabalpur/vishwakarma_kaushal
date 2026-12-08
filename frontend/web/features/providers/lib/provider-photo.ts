import { publicEnv } from "@/config/env";

/**
 * A provider's profile photo, served by the API (public once approved; before that only for the provider and
 * reviewers). photoId changes with every upload, so it is added to the URL to fetch a new photo at once.
 */
export function providerPhotoUrl(providerId: string, photoId: string): string {
  return `${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/providers/${providerId}/photo?v=${photoId}`;
}
