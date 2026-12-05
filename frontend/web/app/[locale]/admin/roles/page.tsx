import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { RolesManager } from "@/features/admin";
import { getPermissions, getRoles } from "@/features/admin/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.roles"))("title") };
}

export default async function AdminRolesPage() {
  const [t, tCommon, roles, permissions] = await Promise.all([
    getTranslations("admin.roles"),
    getTranslations("common"),
    getRoles(),
    getPermissions(),
  ]);

  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      {roles && permissions ? (
        <RolesManager roles={roles} permissions={permissions} />
      ) : (
        <EmptyState title={tCommon("noPermission")} />
      )}
    </>
  );
}
