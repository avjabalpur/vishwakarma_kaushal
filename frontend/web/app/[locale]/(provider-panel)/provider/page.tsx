import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { PageHeader } from "@/components/shared/page-header";
import { ProviderDashboard } from "@/features/provider-panel/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("providerPanel.dashboard"))("title") };
}

export default async function ProviderHomePage() {
  const t = await getTranslations("providerPanel.dashboard");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <ProviderDashboard />
    </>
  );
}
