import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { CategoriesManager } from "@/features/admin";
import { getAdminCategories } from "@/features/admin/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.categories"))("title") };
}

export default async function AdminCategoriesPage() {
  const t = await getTranslations("admin.categories");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Categories />
      </Suspense>
    </>
  );
}

async function Categories() {
  const [tCommon, categories] = await Promise.all([getTranslations("common"), getAdminCategories()]);
  return categories ? (
    <CategoriesManager categories={categories} />
  ) : (
    <EmptyState title={tCommon("noPermission")} />
  );
}
