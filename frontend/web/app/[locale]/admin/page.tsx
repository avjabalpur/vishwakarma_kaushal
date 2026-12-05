import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { PageHeader } from "@/components/shared/page-header";
import { AdminDashboard } from "@/features/admin";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.dashboard"))("title") };
}

export default async function AdminHomePage() {
  const t = await getTranslations("admin.dashboard");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <AdminDashboard />
    </>
  );
}
