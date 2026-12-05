import { publicEnv } from "@/config/env";

const UPLOAD_URL = `${publicEnv.NEXT_PUBLIC_API_BASE_URL}/api/v1/me/provider/application/documents`;

/** Multipart upload of one verification document. Resolves to { error } like openapi-fetch calls do. */
export async function uploadDocument(evidenceType: string, file: File): Promise<{ error?: unknown }> {
  const form = new FormData();
  form.append("evidenceType", evidenceType);
  form.append("consent", "true");
  form.append("file", file);
  const response = await fetch(UPLOAD_URL, {
    method: "POST",
    body: form,
    credentials: "include",
    headers: { "X-VK-Client": "web" },
  });
  if (response.ok) return {};
  return { error: await response.json().catch(() => ({ status: response.status })) };
}

/** Where the provider can open their own uploaded document (served by the API after an ownership check). */
export function ownDocumentUrl(documentId: string): string {
  return `${UPLOAD_URL}/${documentId}`;
}
