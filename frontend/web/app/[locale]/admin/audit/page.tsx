import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { PageHeader } from "@/components/shared/page-header";
import { AuditList } from "@/features/admin";
import { readSearchParam } from "@/features/search";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.audit"))("title") };
}

export default async function AdminAuditPage({ searchParams }: PageProps<"/[locale]/admin/audit">) {
  const [t, params] = await Promise.all([getTranslations("admin.audit"), searchParams]);
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <AuditList page={Number(readSearchParam(params.page)) || undefined} />
    </>
  );
}
