import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { notFound } from "next/navigation";

/** This page never renders, so there is no instant navigation to check. */
export const instant = false;

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("common.notFound"))("title") };
}

/** Any admin address without a page of its own: shows not-found.tsx inside the admin panel. */
export default function UnknownAdminPage() {
  notFound();
}
