import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { getPublicProfile, ProviderProfile } from "@/features/portfolio/server";

export async function generateMetadata({
  params,
}: PageProps<"/[locale]/professionals/[id]">): Promise<Metadata> {
  const { id } = await params;
  const [profile, t] = await Promise.all([getPublicProfile(id), getTranslations("portfolio.profile")]);
  if (!profile) return { title: t("notFoundTitle") };
  return {
    title: t("metaTitle", { name: profile.displayName }),
    description: t("metaDescription", { name: profile.displayName }),
  };
}

/** A professional's public page: profile, services, past work and reviews. */
export default function ProfessionalPage({ params }: PageProps<"/[locale]/professionals/[id]">) {
  return (
    <Container className="flex max-w-4xl flex-col gap-6 py-8 sm:py-12">
      <Suspense
        fallback={
          <div className="h-96 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <Profile params={params} />
      </Suspense>
    </Container>
  );
}

async function Profile({ params }: { params: PageProps<"/[locale]/professionals/[id]">["params"] }) {
  const { id } = await params;
  return <ProviderProfile providerId={id} />;
}
