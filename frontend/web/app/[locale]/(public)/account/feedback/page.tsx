import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { FeedbackCentre } from "@/features/feedback/server";
import { readSearchParam } from "@/features/search";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("feedback");
  return { title: t("metaTitle"), robots: { index: false } };
}

/** Feedback, suggestions and complaints about the platform. proxy.ts redirects visitors without a session. */
export default async function AccountFeedbackPage({ searchParams }: PageProps<"/[locale]/account/feedback">) {
  const t = await getTranslations("feedback");
  return (
    <Container className="flex max-w-3xl flex-col gap-6 py-10 sm:py-14">
      <div className="flex flex-col gap-2">
        <h1 className="text-3xl font-bold tracking-tight">{t("title")}</h1>
        <p className="text-muted-foreground">{t("description")}</p>
      </div>
      <Suspense
        fallback={
          <div className="h-96 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <Centre searchParams={searchParams} />
      </Suspense>
    </Container>
  );
}

async function Centre({
  searchParams,
}: {
  searchParams: PageProps<"/[locale]/account/feedback">["searchParams"];
}) {
  const page = Number(readSearchParam((await searchParams).page)) || undefined;
  return <FeedbackCentre source="website" page={page} />;
}
