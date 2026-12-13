import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { LegalPage, privacyPolicy } from "@/features/legal/server";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("legal");
  return { title: t("privacyTitle"), description: t("privacyDescription") };
}

export default async function PrivacyPage() {
  const t = await getTranslations("legal");
  return <LegalPage title={t("privacyTitle")} document={privacyPolicy} />;
}
