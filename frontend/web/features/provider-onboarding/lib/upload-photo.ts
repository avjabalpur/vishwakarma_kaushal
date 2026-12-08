import { publicEnv } from "@/config/env";

const PHOTO_URL = `${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/me/provider/photo`;
const MAX_SIDE = 800;

/**
 * Shrinks a photo to at most 800 px on its longest side and saves it as JPEG. Phone photos are often several MB;
 * this keeps uploads quick on mobile data, and redrawing drops the photo's hidden details (EXIF), such as the
 * location where it was taken. Returns the original file if the browser cannot read it.
 */
async function shrink(file: File): Promise<Blob> {
  try {
    const bitmap = await createImageBitmap(file);
    const scale = Math.min(1, MAX_SIDE / Math.max(bitmap.width, bitmap.height));
    const canvas = document.createElement("canvas");
    canvas.width = Math.round(bitmap.width * scale);
    canvas.height = Math.round(bitmap.height * scale);
    canvas.getContext("2d")?.drawImage(bitmap, 0, 0, canvas.width, canvas.height);
    bitmap.close();
    const blob = await new Promise<Blob | null>((resolve) => canvas.toBlob(resolve, "image/jpeg", 0.85));
    return blob ?? file;
  } catch {
    return file;
  }
}

async function send(method: "PUT" | "DELETE", body?: FormData): Promise<{ error?: unknown }> {
  const response = await fetch(PHOTO_URL, {
    method,
    body,
    credentials: "include",
    headers: { "X-VK-Client": "web" },
  });
  if (response.ok) return {};
  return { error: await response.json().catch(() => ({ status: response.status })) };
}

/** Uploads the signed-in provider's profile photo. Resolves to { error } like openapi-fetch calls do. */
export async function uploadProfilePhoto(file: File): Promise<{ error?: unknown }> {
  const form = new FormData();
  form.append("file", await shrink(file), "photo.jpg");
  return send("PUT", form);
}

export function removeProfilePhoto(): Promise<{ error?: unknown }> {
  return send("DELETE");
}
