import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { PageHeader } from "@/components/shared/page-header";
import { ApplicationsList } from "@/features/admin";
import { readSearchParam } from "@/features/search";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.applications"))("title") };
}

export default async function AdminApplicationsPage({
  searchParams,
}: PageProps<"/[locale]/admin/applications">) {
  const [t, params] = await Promise.all([getTranslations("admin.applications"), searchParams]);
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <ApplicationsList
        status={readSearchParam(params.status)}
        page={Number(readSearchParam(params.page)) || undefined}
      />
    </>
  );
}
