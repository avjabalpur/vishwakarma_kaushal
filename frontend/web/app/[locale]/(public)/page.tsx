import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { HeroSection, HowItWorks, ProviderCta, WhyVishwakarmaKaushal } from "@/features/home";
import { FeaturedProviders } from "@/features/providers";
import { ServicesSection } from "@/features/services";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("home.meta");
  return { title: { absolute: t("title") }, description: t("description") };
}

export default function HomePage() {
  return (
    <>
      <HeroSection />
      <ServicesSection />
      <HowItWorks />
      <WhyVishwakarmaKaushal />
      <FeaturedProviders />
      <ProviderCta />
    </>
  );
}
