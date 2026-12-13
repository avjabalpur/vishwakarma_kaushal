import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { LegalPage, termsOfUse } from "@/features/legal/server";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("legal");
  return { title: t("termsTitle"), description: t("termsDescription") };
}

export default async function TermsPage() {
  const t = await getTranslations("legal");
  return <LegalPage title={t("termsTitle")} document={termsOfUse} />;
}
