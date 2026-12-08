import { ProviderAvatar } from "@/features/providers";
import type { ProviderProfile } from "../types/onboarding";
import { ProfilePhotoField } from "./profile-photo-field";

/** The provider's photo with upload, change and remove (registration and the panel's profile page). */
export function ProfilePhoto({ profile }: { profile: ProviderProfile }) {
  return (
    <ProfilePhotoField
      hasPhoto={Boolean(profile.photoId)}
      preview={
        <ProviderAvatar
          providerId={profile.id}
          photoId={profile.photoId}
          name={profile.displayName}
          size="xl"
        />
      }
    />
  );
}
