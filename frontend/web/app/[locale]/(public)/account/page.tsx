import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Container } from "@/components/shared/container";
import { AccountSummary } from "@/features/auth";
import { RecentReceipts } from "@/features/bookings/server";
import { MyReferral } from "@/features/referrals/server";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("auth.account");
  return { title: t("metaTitle"), robots: { index: false } };
}

/** Signed-in area. proxy.ts already redirects visitors without a session; AccountSummary checks again. */
export default async function AccountPage() {
  const t = await getTranslations("auth.account");
  return (
    <Container className="flex max-w-3xl flex-col gap-6 py-10 sm:py-14">
      <h1 className="text-3xl font-bold tracking-tight">{t("title")}</h1>
      <Suspense
        fallback={
          <div className="h-48 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <AccountSummary />
      </Suspense>
      <Suspense
        fallback={
          <div className="h-40 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <RecentReceipts />
      </Suspense>
      <Suspense>
        <MyReferral />
      </Suspense>
    </Container>
  );
}
