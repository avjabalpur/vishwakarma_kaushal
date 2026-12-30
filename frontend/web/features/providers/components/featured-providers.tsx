import { getLocale, getTranslations } from "next-intl/server";
import { Container } from "@/components/shared/container";
import { SectionHeading } from "@/components/shared/section-heading";
import { getFeaturedProviders } from "../queries/get-featured-providers";
import { ProviderResultCard } from "./provider-result-card";

/**
 * Homepage "featured professionals": real, approved professionals who can be booked now, best rated first. Nothing
 * is shown while there are none. Read at request time: render inside <Suspense>.
 */
export async function FeaturedProviders() {
  const [featured, t, locale] = await Promise.all([
    getFeaturedProviders(),
    getTranslations("providers.featured"),
    getLocale(),
  ]);
  if (featured.length === 0) return null;

  return (
    <section aria-labelledby="featured-title" className="py-14 sm:py-20">
      <Container className="flex flex-col gap-8">
        <SectionHeading
          id="featured-title"
          eyebrow={t("eyebrow")}
          title={t("title")}
          description={t("description")}
        />
        <ul className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
          {featured.map(({ provider, cityNameEn, cityNameHi }) => (
            <li key={provider.id}>
              <ProviderResultCard provider={provider} cityName={locale === "hi" ? cityNameHi : cityNameEn} />
            </li>
          ))}
        </ul>
      </Container>
    </section>
  );
}
