import { ArrowLeft } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { PageHeader } from "@/components/shared/page-header";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { getCurrentUser } from "@/features/auth/server";
import { Link } from "@/i18n/navigation";
import { formatDateTime } from "@/lib/format-date";
import { formatIndianPhone } from "@/lib/format-phone";
import { hasAdminAccess, permissionKey } from "../lib/access";
import { getAdminUser, getRoles } from "../queries/admin-queries";
import { UserRolesForm } from "./user-roles-form";
import { UserStatusActions } from "./user-status-actions";

export async function UserDetail({ id }: { id: string }) {
  const [user, roles, viewer, t, tUsers, tPerm, tCommon, locale] = await Promise.all([
    getAdminUser(id),
    getRoles(),
    getCurrentUser(),
    getTranslations("admin.user"),
    getTranslations("admin.users"),
    getTranslations("admin.permissions"),
    getTranslations("common"),
    getLocale(),
  ]);

  const back = (
    <Link
      href="/admin/users"
      className="tap-area inline-flex items-center gap-1 text-sm font-semibold text-primary"
    >
      <ArrowLeft className="size-4" aria-hidden="true" />
      {t("back")}
    </Link>
  );

  if (!user)
    return (
      <div className="flex flex-col gap-4">
        {back}
        <EmptyState title={tCommon("noPermission")} />
      </div>
    );

  const viewerCan = (permission: string) => Boolean(viewer?.permissions.includes(permission));
  const canManageRoles = viewerCan("users.roles.manage");
  const statusLocked = hasAdminAccess(user.permissions) && !canManageRoles;
  const canChangeStatus = viewerCan("users.status.manage") && !statusLocked && viewer?.id !== user.id;
  const roleNames = new Map((roles ?? []).map((role) => [role.code, role.name]));

  const permissionLabel = (code: string) =>
    tPerm.has(permissionKey(code) as never) ? tPerm(permissionKey(code) as never) : code;
  const statusLabel =
    user.status === "active" || user.status === "blocked" ? tUsers(`statuses.${user.status}`) : user.status;

  return (
    <div className="flex flex-col gap-6">
      {back}
      <PageHeader
        title={user.displayName ?? formatIndianPhone(user.phone)}
        description={formatIndianPhone(user.phone)}
      />

      <Card className="grid gap-4 p-5 sm:grid-cols-2 lg:grid-cols-4">
        <Info label={tUsers("status")}>
          <Badge variant={user.status === "active" ? "success" : "danger"}>{statusLabel}</Badge>
        </Info>
        <Info label={t("locale")}>{user.preferredLocale === "hi" ? "हिन्दी" : "English"}</Info>
        <Info label={tUsers("joined")}>{formatDateTime(user.createdAt, locale)}</Info>
        <Info label={tUsers("lastLogin")}>{formatDateTime(user.lastLoginAt, locale)}</Info>
        <Info label={t("providerProfile")}>{user.hasProviderProfile ? tCommon("yes") : tCommon("no")}</Info>
      </Card>

      <div className="grid gap-6 lg:grid-cols-2">
        <Card className="flex flex-col gap-4 p-5">
          <h2 className="text-lg font-bold">{t("rolesTitle")}</h2>
          {canManageRoles ? (
            <UserRolesForm userId={user.id} allRoles={roles ?? []} currentRoles={user.roles} />
          ) : (
            <>
              <p className="text-sm text-muted-foreground">{t("rolesReadOnly")}</p>
              <ul className="flex flex-wrap gap-1.5">
                {user.roles.map((role) => (
                  <li key={role}>
                    <Badge>{roleNames.get(role) ?? role}</Badge>
                  </li>
                ))}
              </ul>
            </>
          )}
        </Card>
        <div className="flex flex-col gap-6">
          {(canChangeStatus || statusLocked) && (
            <Card className="flex flex-col gap-4 p-5">
              <h2 className="text-lg font-bold">{t("statusTitle")}</h2>
              {canChangeStatus ? (
                <UserStatusActions userId={user.id} status={user.status} />
              ) : (
                <p className="text-sm text-muted-foreground">{t("statusLocked")}</p>
              )}
            </Card>
          )}
          <Card className="flex flex-col gap-3 p-5">
            <h2 className="text-lg font-bold">{t("permissions")}</h2>
            <ul className="flex flex-wrap gap-1.5">
              {user.permissions.map((p) => (
                <li key={p}>
                  <Badge>{permissionLabel(p)}</Badge>
                </li>
              ))}
            </ul>
          </Card>
        </div>
      </div>
    </div>
  );
}

function Info({ label, children }: { label: string; children: React.ReactNode }) {
  return (
    <div className="flex flex-col gap-1">
      <span className="text-sm text-muted-foreground">{label}</span>
      <span className="font-semibold">{children}</span>
    </div>
  );
}
