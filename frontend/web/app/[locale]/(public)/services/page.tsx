import type { Metadata } from "next";
import { getLocale, getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { readSearchParam } from "@/features/search";
import { CityPicker, getSelectedCity, ServiceDirectory } from "@/features/services/server";
import { pageMetadata } from "@/lib/page-metadata";

export async function generateMetadata(): Promise<Metadata> {
  const [t, locale] = await Promise.all([getTranslations("services.page"), getLocale()]);
  return pageMetadata({
    path: "/services",
    locale,
    title: t("metaTitle"),
    description: t("description"),
  });
}

export default async function ServicesPage({ searchParams }: PageProps<"/[locale]/services">) {
  const t = await getTranslations("services.page");
  return (
    <Container className="flex flex-col gap-6 py-10 sm:py-14">
      <div className="flex flex-col gap-2">
        <h1 className="text-3xl font-bold tracking-tight">{t("title")}</h1>
        <p className="text-muted-foreground">{t("description")}</p>
      </div>
      <Suspense
        fallback={
          <div className="h-96 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <Directory searchParams={searchParams} />
      </Suspense>
    </Container>
  );
}

/** Reads search params and the session (request-time data), so it streams in behind <Suspense>. */
async function Directory({ searchParams }: Pick<PageProps<"/[locale]/services">, "searchParams">) {
  const params = await searchParams;
  const query = readSearchParam(params.q);
  const { city, cities } = await getSelectedCity({
    city: readSearchParam(params.city),
    location: readSearchParam(params.location),
  });
  const t = await getTranslations("services.page");
  return (
    <div className="flex flex-col gap-6">
      <CityPicker cities={cities} selected={city} />
      {!city && (
        <p className="rounded-lg bg-accent-soft px-4 py-3 text-sm text-navy-900">{t("chooseCity")}</p>
      )}
      {query && <p className="text-sm text-muted-foreground">{t("searchedFor", { query })}</p>}
      <ServiceDirectory city={city} query={query} />
    </div>
  );
}
