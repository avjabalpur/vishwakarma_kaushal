import { publicEnv } from "@/config/env";
import { shrinkPhoto } from "@/lib/shrink-photo";

/** Booking photos are private: the browser loads them from the API with the sign-in cookie, never from a public URL. */
export function bookingPhotoUrl(bookingId: string, fileId: string): string {
  return `${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/bookings/${bookingId}/photos/${fileId}`;
}

/** Uploads one photo (shrunk first). Kind is for the professional: before or after. Resolves to { error } like openapi-fetch. */
export async function uploadBookingPhoto(
  bookingId: string,
  file: File,
  kind?: "before" | "after",
): Promise<{ error?: unknown }> {
  const form = new FormData();
  form.append("file", await shrinkPhoto(file), "photo.jpg");
  if (kind) form.append("kind", kind);
  const response = await fetch(`${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/bookings/${bookingId}/photos`, {
    method: "POST",
    body: form,
    credentials: "include",
    headers: { "X-VK-Client": "web" },
  });
  if (response.ok) return {};
  return { error: await response.json().catch(() => ({ status: response.status })) };
}
