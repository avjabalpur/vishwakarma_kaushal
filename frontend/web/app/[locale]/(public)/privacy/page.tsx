import type { Metadata } from "next";
import { getLocale, getTranslations } from "next-intl/server";
import { PRIVACY_PATH } from "@/features/legal";
import { LegalPage, privacyPolicy } from "@/features/legal/server";
import { pageMetadata } from "@/lib/page-metadata";

export async function generateMetadata(): Promise<Metadata> {
  const [t, locale] = await Promise.all([getTranslations("legal"), getLocale()]);
  return pageMetadata({
    path: PRIVACY_PATH,
    locale,
    title: t("privacyTitle"),
    description: t("privacyDescription"),
  });
}

export default async function PrivacyPage() {
  const t = await getTranslations("legal");
  return <LegalPage title={t("privacyTitle")} document={privacyPolicy} />;
}
