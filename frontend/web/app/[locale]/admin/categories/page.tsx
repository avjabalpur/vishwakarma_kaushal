import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { CategoriesManager } from "@/features/admin";
import { getAdminCategories } from "@/features/admin/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.categories"))("title") };
}

export default async function AdminCategoriesPage() {
  const [t, tCommon, categories] = await Promise.all([
    getTranslations("admin.categories"),
    getTranslations("common"),
    getAdminCategories(),
  ]);

  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      {categories ? (
        <CategoriesManager categories={categories} />
      ) : (
        <EmptyState title={tCommon("noPermission")} />
      )}
    </>
  );
}
