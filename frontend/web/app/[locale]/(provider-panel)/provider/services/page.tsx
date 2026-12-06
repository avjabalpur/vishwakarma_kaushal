import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { PageHeader } from "@/components/shared/page-header";
import { ProviderServicesEditor } from "@/features/provider-panel/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("providerPanel.services"))("title") };
}

export default async function ProviderServicesPage() {
  const t = await getTranslations("providerPanel.services");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <ProviderServicesEditor />
    </>
  );
}
