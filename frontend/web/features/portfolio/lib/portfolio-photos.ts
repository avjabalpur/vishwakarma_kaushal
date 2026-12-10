import { publicEnv } from "@/config/env";
import { shrinkPhoto } from "@/lib/shrink-photo";

/**
 * A portfolio photo, served by the API: public for published projects of approved professionals, otherwise only for
 * the professional and admins (sent with the sign-in cookie). A photo never changes, so its URL can be cached.
 */
export function portfolioPhotoUrl(providerId: string, fileId: string): string {
  return `${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/providers/${providerId}/portfolio/${fileId}`;
}

/**
 * Adds a photo to a project. It is re-drawn and shrunk in the browser first, which also drops hidden details such as
 * the GPS location (the API removes them too). Resolves to { error } like openapi-fetch.
 */
export async function uploadPortfolioPhoto(
  projectId: string,
  file: File,
  caption: string,
): Promise<{ error?: unknown }> {
  const form = new FormData();
  form.append("file", await shrinkPhoto(file), "photo.jpg");
  if (caption.trim()) form.append("caption", caption.trim());
  const response = await fetch(
    `${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/me/provider/portfolio/${projectId}/photos`,
    {
      method: "POST",
      body: form,
      credentials: "include",
      headers: { "X-VK-Client": "web" },
    },
  );
  if (response.ok) return {};
  return { error: await response.json().catch(() => ({ status: response.status })) };
}
