import type { Metadata } from "next";
import { getLocale, getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { getPublicProfile, ProviderProfile } from "@/features/portfolio/server";
import { providerNames } from "@/features/providers";
import { readListParams } from "@/lib/list-query";
import { pageMetadata } from "@/lib/page-metadata";

export async function generateMetadata({
  params,
}: PageProps<"/[locale]/professionals/[id]">): Promise<Metadata> {
  const { id } = await params;
  const [profile, t, locale] = await Promise.all([
    getPublicProfile(id).catch(() => null), // the page itself shows the error
    getTranslations("portfolio.profile"),
    getLocale(),
  ]);
  if (!profile) return { title: t("notFoundTitle") };
  const { title: name } = providerNames(profile);
  return pageMetadata({
    path: `/professionals/${id}`,
    locale,
    title: t("metaTitle", { name }),
    description: t("metaDescription", { name }),
  });
}

/** A professional's public page: profile, services, past work and reviews. */
export default function ProfessionalPage({
  params,
  searchParams,
}: PageProps<"/[locale]/professionals/[id]">) {
  return (
    <Container className="flex max-w-4xl flex-col gap-6 py-8 sm:py-12">
      <Suspense
        fallback={
          <div className="h-96 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <Profile params={params} searchParams={searchParams} />
      </Suspense>
    </Container>
  );
}

async function Profile({
  params,
  searchParams,
}: Pick<PageProps<"/[locale]/professionals/[id]">, "params" | "searchParams">) {
  const [{ id }, query] = await Promise.all([params, searchParams]);
  // Only the reviews' sort: the profile itself takes no other options.
  const { sort, dir } = readListParams(query);
  return <ProviderProfile providerId={id} reviewSort={{ sort, dir }} />;
}
