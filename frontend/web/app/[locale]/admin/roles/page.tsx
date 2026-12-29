import type { Metadata } from "next";
import { getTranslations } from "next-intl/server";
import { Suspense } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { PanelContentSkeleton } from "@/components/shared/panel-page-skeleton";
import { RolesManager } from "@/features/admin";
import { getPermissions, getRoles } from "@/features/admin/server";
import { getCurrentUser } from "@/features/auth/server";

export async function generateMetadata(): Promise<Metadata> {
  return { title: (await getTranslations("admin.roles"))("title") };
}

export default async function AdminRolesPage() {
  const t = await getTranslations("admin.roles");
  return (
    <>
      <PageHeader title={t("title")} description={t("description")} />
      <Suspense fallback={<PanelContentSkeleton />}>
        <Roles />
      </Suspense>
    </>
  );
}

async function Roles() {
  const [tCommon, roles, permissions, user] = await Promise.all([
    getTranslations("common"),
    getRoles(),
    getPermissions(),
    getCurrentUser(),
  ]);
  return roles && permissions && user?.permissions.includes("users.roles.manage") ? (
    <RolesManager roles={roles} permissions={permissions} />
  ) : (
    <EmptyState title={tCommon("noPermission")} />
  );
}
