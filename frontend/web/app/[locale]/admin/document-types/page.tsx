import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { EvidenceTypesManager } from "@/features/admin";
import { getEvidenceTypes } from "@/features/admin/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.documentTypes"))("title") };
}

export default async function AdminDocumentTypesPage() {
  const t = await getTranslations("admin.documentTypes");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <DocumentTypes />
      </Suspense>
    </>
  );
}

async function DocumentTypes() {
  const [tCommon, types] = await Promise.all([getTranslations("common"), getEvidenceTypes()]);
  return types ? <EvidenceTypesManager types={types} /> : <EmptyState title={tCommon("noPermission")} />;
}
