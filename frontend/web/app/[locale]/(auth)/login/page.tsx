import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { Wordmark } from "@/components/shared/wordmark";
import { Card } from "@/components/ui/card";
import { LoginForm } from "@/features/auth";
import { getReferralCodeFromCookie } from "@/features/referrals/server";

export async function generateMetadata(): Promise<Metadata> {
  const t = await getTranslations("auth.login");
  return { title: t("metaTitle"), robots: { index: false } };
}

/** Minimal, centred sign-in page (no site header, so the task stays focused). */
export default async function LoginPage() {
  const t = await getTranslations("auth.login");

  return (
    <main id="main" className="flex flex-1 flex-col items-center justify-center gap-8 px-4 py-10">
      <Wordmark />
      <Card className="flex w-full max-w-md flex-col gap-6 p-6 sm:p-8">
        <div className="flex flex-col gap-2">
          <h1 className="text-2xl font-bold tracking-tight">{t("title")}</h1>
          <p className="text-muted-foreground">{t("subtitle")}</p>
        </div>
        {/* LoginForm reads ?next= (useSearchParams), so it renders behind <Suspense>. */}
        <Suspense fallback={<div className="h-40" aria-hidden="true" />}>
          <LoginWithReferral />
        </Suspense>
        <p className="text-xs text-muted-foreground">{t("consent")}</p>
      </Card>
    </main>
  );
}

/** Reads a code remembered from an invite link (request-time cookie), so it renders behind <Suspense>. */
async function LoginWithReferral() {
  return <LoginForm initialReferralCode={await getReferralCodeFromCookie()} />;
}
