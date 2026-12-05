import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { ApplicationReview } from "@/features/admin";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.applications"))("title") };
}

export default async function AdminApplicationPage({
  params,
}: PageProps<"/[locale]/admin/applications/[id]">) {
  const { id } = await params;
  return <ApplicationReview id={id} />;
}
