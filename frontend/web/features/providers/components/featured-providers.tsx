import { Info } from "lucide-react";
import { useTranslations } from "next-intl";
import { Container } from "@/components/shared/container";
import { SectionHeading } from "@/components/shared/section-heading";
import { showDemoContent } from "@/config/env";
import { DEMO_PROVIDERS } from "../data/demo-providers";
import { ProviderCard } from "./provider-card";

/**
 * Homepage "featured professionals". Until real, approved providers exist this shows clearly labelled demo
 * profiles, and only when demo content is switched on.
 */
export function FeaturedProviders() {
  const t = useTranslations("providers.featured");
  const tCommon = useTranslations("common");

  if (!showDemoContent) {
    return null;
  }

  return (
    <section aria-labelledby="featured-title" className="py-14 sm:py-20">
      <Container className="flex flex-col gap-8">
        <SectionHeading
          id="featured-title"
          eyebrow={t("eyebrow")}
          title={t("title")}
          description={t("description")}
        />
        <p className="flex items-start gap-2 rounded-lg bg-accent-soft px-4 py-3 text-sm text-navy-900">
          <Info className="mt-0.5 size-4 shrink-0" aria-hidden="true" />
          {tCommon("demoNotice")}
        </p>
        <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {DEMO_PROVIDERS.map((provider) => (
            <li key={provider.id}>
              <ProviderCard provider={provider} />
            </li>
          ))}
        </ul>
      </Container>
    </section>
  );
}
