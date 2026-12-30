import { publicEnv } from "@/config/env";
import { shrinkPhoto } from "@/lib/shrink-photo";

/** Booking photos are private: the browser loads them from the API with the sign-in cookie, never from a public URL. */
export function bookingPhotoUrl(bookingId: string, fileId: string): string {
  return `${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/bookings/${bookingId}/photos/${fileId}`;
}

/** The same photo for an admin (needs the bookings permission, not ownership). */
export function adminBookingPhotoUrl(bookingId: string, fileId: string): string {
  return `${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/admin/bookings/${bookingId}/photos/${fileId}`;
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

/** Posts a work update (note, optional next visit date, up to 3 photos, each shrunk). Resolves to { error } like openapi-fetch. */
export async function postWorkUpdate(
  bookingId: string,
  update: { note: string; nextVisitDate: string | null; photos: File[] },
): Promise<{ error?: unknown }> {
  const form = new FormData();
  form.append("note", update.note);
  if (update.nextVisitDate) form.append("nextVisitDate", update.nextVisitDate);
  for (const [index, photo] of update.photos.entries()) {
    form.append("files", await shrinkPhoto(photo), `photo-${index + 1}.jpg`);
  }
  const response = await fetch(`${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/bookings/${bookingId}/updates`, {
    method: "POST",
    body: form,
    credentials: "include",
    headers: { "X-VK-Client": "web" },
  });
  if (response.ok) return {};
  return { error: await response.json().catch(() => ({ status: response.status })) };
}
