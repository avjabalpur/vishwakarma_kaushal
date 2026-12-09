import { publicEnv } from "@/config/env";
import { shrinkPhoto } from "@/lib/shrink-photo";

const PHOTO_URL = `${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/me/provider/photo`;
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
  form.append("file", await shrinkPhoto(file), "photo.jpg");
  return send("PUT", form);
}

export function removeProfilePhoto(): Promise<{ error?: unknown }> {
  return send("DELETE");
}
