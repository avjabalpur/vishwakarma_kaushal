import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { readSearchParam } from "@/features/search";
import { CategoryGrid } from "@/features/services";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("services.page");
  return { title: t("metaTitle"), description: t("description") };
}

export default async function ServicesPage({ searchParams }: PageProps<"/[locale]/services">) {
  const t = await getTranslations("services.page");

  return (
    <Container className="flex flex-col gap-8 py-10 sm:py-14">
      <div className="flex flex-col gap-2">
        <h1 className="text-3xl font-bold tracking-tight">{t("title")}</h1>
        <p className="text-muted-foreground">{t("description")}</p>
      </div>
      <Suspense>
        <SearchNotice searchParams={searchParams} />
      </Suspense>
      <CategoryGrid />
    </Container>
  );
}

/** Reads search params (request-time data), so it streams in behind <Suspense>. */
async function SearchNotice({ searchParams }: Pick<PageProps<"/[locale]/services">, "searchParams">) {
  const params = await searchParams;
  const query = readSearchParam(params.q) ?? readSearchParam(params.trade);
  if (!query) return null;

  const t = await getTranslations("services.page");
  return (
    <p className="rounded-lg bg-accent-soft px-4 py-3 text-sm text-navy-900">{t("searchedFor", { query })}</p>
  );
}
