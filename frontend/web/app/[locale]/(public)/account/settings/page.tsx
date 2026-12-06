import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { AccountSettings } from "@/features/auth";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("auth.settings");
  return { title: t("metaTitle"), robots: { index: false } };
}

export default async function AccountSettingsPage() {
  const t = await getTranslations("auth.settings");
  return (
    <Container className="flex max-w-3xl flex-col gap-6 py-10 sm:py-14">
      <h1 className="text-3xl font-bold tracking-tight">{t("title")}</h1>
      <Suspense
        fallback={
          <div className="h-64 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <AccountSettings />
      </Suspense>
    </Container>
  );
}
