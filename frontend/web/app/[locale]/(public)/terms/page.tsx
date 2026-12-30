import type { Metadata } from "next";
import { getLocale, getTranslations } from "next-intl/server";
import { TERMS_PATH } from "@/features/legal";
import { LegalPage, termsOfUse } from "@/features/legal/server";
import { pageMetadata } from "@/lib/page-metadata";

export async function generateMetadata(): Promise<Metadata> {
  const [t, locale] = await Promise.all([getTranslations("legal"), getLocale()]);
  return pageMetadata({
    path: TERMS_PATH,
    locale,
    title: t("termsTitle"),
    description: t("termsDescription"),
  });
}

export default async function TermsPage() {
  const t = await getTranslations("legal");
  return <LegalPage title={t("termsTitle")} document={termsOfUse} />;
}
