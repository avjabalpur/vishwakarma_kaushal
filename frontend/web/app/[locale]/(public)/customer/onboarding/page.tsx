import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { safeNextPath } from "@/features/auth";
import { CustomerOnboardingView } from "@/features/customer-onboarding/server";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("customerOnboarding");
  return { title: t("metaTitle"), robots: { index: false } };
}

export default async function CustomerOnboardingPage({
  searchParams,
}: PageProps<"/[locale]/customer/onboarding">) {
  const t = await getTranslations("customerOnboarding");
  return (
    <Container className="flex max-w-2xl flex-col gap-6 py-8 sm:py-12">
      <div className="flex flex-col gap-1">
        <h1 className="text-3xl font-bold tracking-tight">{t("title")}</h1>
        <p className="text-muted-foreground">{t("subtitle")}</p>
      </div>
      <Suspense
        fallback={
          <div className="h-96 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <StepFromQuery searchParams={searchParams} />
      </Suspense>
    </Container>
  );
}

async function StepFromQuery({
  searchParams,
}: {
  searchParams: PageProps<"/[locale]/customer/onboarding">["searchParams"];
}) {
  const { step, next } = await searchParams;
  return (
    <CustomerOnboardingView
      requestedStep={typeof step === "string" ? step : undefined}
      next={typeof next === "string" ? safeNextPath(next) : undefined}
    />
  );
}
