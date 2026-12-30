import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { ProviderSchedule } from "@/features/bookings/server";
import { ApprovedOnly, ProviderDashboard } from "@/features/provider-panel/server";
import { MyReferral } from "@/features/referrals/server";

export async function generateMetadata(): Promise<Metadata> {
  const [t, tLayout] = await Promise.all([
    getTranslations("providerPanel.dashboard"),
    getTranslations("layout"),
  ]);
  // The layout's title template applies only to the pages below this one.
  return { title: { absolute: `${t("title")} | ${tLayout("providerPanel")}` } };
}

export default async function ProviderHomePage() {
  const t = await getTranslations("providerPanel.dashboard");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <ApprovedOnly>
          <ProviderDashboard />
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
        </ApprovedOnly>
      </Suspense>
    </>
  );
}
