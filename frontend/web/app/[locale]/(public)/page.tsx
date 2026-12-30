import type { Metadata } from "next";
import { getLocale, getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { HeroSection, HowItWorks, ProviderCta, WhyVishwakarmaKaushal } from "@/features/home";
import { FeaturedProviders } from "@/features/providers/server";
import { ServicesSection } from "@/features/services";
import { pageMetadata } from "@/lib/page-metadata";

export async function generateMetadata(): Promise<Metadata> {
  const [t, locale] = await Promise.all([getTranslations("home.meta"), getLocale()]);
  return pageMetadata({
    path: "/",
    locale,
    title: t("title"),
    description: t("description"),
    fullTitle: true,
  });
}

export default function HomePage() {
  return (
    <>
      <HeroSection />
      <ServicesSection />
      <HowItWorks />
      <WhyVishwakarmaKaushal />
      <Suspense>
        <FeaturedProviders />
      </Suspense>
      <ProviderCta />
    </>
  );
}
