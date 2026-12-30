import { ArrowLeft } from "lucide-react";
import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { getLocale, getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { localizedName } from "@/features/catalog";
import { getCategories } from "@/features/catalog/server";
import { ProviderResults } from "@/features/providers/server";
import { readSearchParam } from "@/features/search";
import { readListParams } from "@/lib/list-query";
import { pageMetadata } from "@/lib/page-metadata";
import { CityPicker, getSelectedCity, ServiceUnavailable } from "@/features/services/server";
import { Link } from "@/i18n/navigation";

async function findService(slug: string) {
  return (await getCategories()).find((c) => c.slug === slug) ?? null;
}

export async function generateMetadata({
  params,
}: PageProps<"/[locale]/services/[slug]">): Promise<Metadata> {
  const { slug } = await params;
  const [service, locale, t] = await Promise.all([
    findService(slug),
    getLocale(),
    getTranslations("services.detail"),
  ]);
  if (!service) return {};
  const name = localizedName(service, locale);
  return pageMetadata({
    path: `/services/${slug}`,
    locale,
    title: t("metaTitle", { service: name }),
    description: t("metaDescription", { service: name }),
  });
}

/** Every service and trade page is known ahead (the catalog is cached); new ones still render on request. */
export async function generateStaticParams() {
  return (await getCategories()).map((c) => ({ slug: c.slug }));
}

/** One service or trade: the professionals for it in the customer's city, or why there are none yet. */
export default function ServicePage({ params, searchParams }: PageProps<"/[locale]/services/[slug]">) {
  return (
    <Container className="flex flex-col gap-6 py-8 sm:py-12">
      <Suspense
        fallback={
          <div className="h-96 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <ServiceHeader params={params} />
        <ServiceInCity params={params} searchParams={searchParams} />
      </Suspense>
    </Container>
  );
}

async function ServiceHeader({ params }: { params: PageProps<"/[locale]/services/[slug]">["params"] }) {
  const { slug } = await params;
  const [categories, locale, t] = await Promise.all([
    getCategories(),
    getLocale(),
    getTranslations("services.detail"),
  ]);
  const service = categories.find((c) => c.slug === slug);
  if (!service) notFound();
  const trade = service.parentId ? categories.find((c) => c.id === service.parentId) : null;
  return (
    <>
      <Link
        href="/services"
        className="inline-flex min-h-11 w-fit items-center gap-1.5 text-sm font-semibold text-primary hover:underline"
      >
        <ArrowLeft className="size-4" aria-hidden="true" />
        {t("back")}
      </Link>
      <div className="flex flex-col gap-1">
        {trade && <p className="text-sm font-medium text-muted-foreground">{localizedName(trade, locale)}</p>}
        <h1 className="text-3xl font-bold tracking-tight">{localizedName(service, locale)}</h1>
      </div>
    </>
  );
}

async function ServiceInCity({
  params,
  searchParams,
}: {
  params: PageProps<"/[locale]/services/[slug]">["params"];
  searchParams: PageProps<"/[locale]/services/[slug]">["searchParams"];
}) {
  const [{ slug }, query] = await Promise.all([params, searchParams]);
  const service = await findService(slug);
  if (!service) return null;
  const { city, cities } = await getSelectedCity({ city: readSearchParam(query.city) });
  const t = await getTranslations("services.detail");

  if (!city) {
    return (
      <div className="flex flex-col gap-4 rounded-(--radius-card) border border-border bg-surface p-5 sm:p-6">
        <p className="font-semibold">{t("chooseCity")}</p>
        <CityPicker cities={cities} selected={null} />
      </div>
    );
  }

  const offered = await getCategories({ regionId: city.id, audience: "customers" });
  return (
    <div className="flex flex-col gap-6">
      <CityPicker cities={cities} selected={city} />
      {offered.some((c) => c.id === service.id) ? (
        <ProviderResults
          service={service}
          city={city}
          pathname={`/services/${slug}`}
          list={readListParams(query)}
        />
      ) : (
        <ServiceUnavailable service={service} city={city} />
      )}
    </div>
  );
}
