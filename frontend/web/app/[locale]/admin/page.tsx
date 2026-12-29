import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { AdminDashboard } from "@/features/admin";

export async function generateMetadata(): Promise<Metadata> {
  const [t, tLayout] = await Promise.all([getTranslations("admin.dashboard"), getTranslations("layout")]);
  // The layout's title template applies only to the pages below this one.
  return { title: { absolute: `${t("title")} | ${tLayout("adminPanel")}` } };
}

export default async function AdminHomePage() {
  const t = await getTranslations("admin.dashboard");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <AdminDashboard />
      </Suspense>
    </>
  );
}
