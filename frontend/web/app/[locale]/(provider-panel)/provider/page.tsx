import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { ProviderSchedule } from "@/features/bookings/server";
import { ProviderDashboard } from "@/features/provider-panel/server";
import { MyReferral } from "@/features/referrals/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("providerPanel.dashboard"))("title") };
}

export default async function ProviderHomePage() {
  const t = await getTranslations("providerPanel.dashboard");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <ProviderDashboard />
      </Suspense>
      <div className="mt-6">
        <Suspense>
          <ProviderSchedule />
        </Suspense>
      </div>
      <div className="mt-6">
        <Suspense>
          <MyReferral />
        </Suspense>
      </div>
    </>
  );
}
