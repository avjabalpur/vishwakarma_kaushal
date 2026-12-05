import { Users } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { formatDate } from "@/lib/format-date";
import { formatIndianPhone } from "@/lib/format-phone";
import { getAdminUsers, getRoles } from "../queries/admin-queries";
import { UsersFilter } from "./users-filter";

type Filters = { search?: string; role?: string; status?: string; page?: number };

/** Filterable, paged list of users. Table on wide screens, cards on phones. */
export async function UsersList({ filters }: { filters: Filters }) {
  const [result, roles, t, tCommon, locale] = await Promise.all([
    getAdminUsers(filters),
    getRoles(),
    getTranslations("admin.users"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  const roleName = new Map((roles ?? []).map((r) => [r.code, r.name]));
  const statusLabel = (status: string) =>
    status === "active" || status === "blocked" || status === "deleted" ? t(`statuses.${status}`) : status;

  return (
    <div className="flex flex-col gap-5">
      <Card className="p-4">
        <UsersFilter roles={(roles ?? []).map((r) => ({ code: r.code, name: r.name }))} initial={filters} />
      </Card>

      {result.items.length === 0 ? (
        <EmptyState icon={<Users />} title={t("empty")} />
      ) : (
        <Card className="overflow-hidden">
          <table className="w-full text-left text-sm">
            <thead className="hidden bg-background text-muted-foreground md:table-header-group">
              <tr>
                <th scope="col" className="px-4 py-3 font-medium">
                  {t("phone")}
                </th>
                <th scope="col" className="px-4 py-3 font-medium">
                  {t("name")}
                </th>
                <th scope="col" className="px-4 py-3 font-medium">
                  {t("roles")}
                </th>
                <th scope="col" className="px-4 py-3 font-medium">
                  {t("status")}
                </th>
                <th scope="col" className="px-4 py-3 font-medium">
                  {t("lastLogin")}
                </th>
                <th scope="col" className="px-4 py-3">
                  <span className="sr-only">{t("view")}</span>
                </th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border">
              {result.items.map((user) => (
                <tr key={user.id} className="flex flex-col gap-1 px-4 py-3 md:table-row md:px-0 md:py-0">
                  <td className="font-semibold md:px-4 md:py-3">{formatIndianPhone(user.phone)}</td>
                  <td className="text-muted-foreground md:px-4 md:py-3">{user.displayName ?? "—"}</td>
                  <td className="md:px-4 md:py-3">
                    <span className="flex flex-wrap gap-1">
                      {user.roles.map((role) => (
                        <Badge key={role} variant={role === "admin" ? "accent" : "neutral"}>
                          {roleName.get(role) ?? role}
                        </Badge>
                      ))}
                    </span>
                  </td>
                  <td className="md:px-4 md:py-3">
                    <Badge variant={user.status === "active" ? "success" : "danger"}>
                      {statusLabel(user.status)}
                    </Badge>
                  </td>
                  <td className="text-muted-foreground md:px-4 md:py-3">
                    {formatDate(user.lastLoginAt, locale)}
                  </td>
                  <td className="md:px-4 md:py-3 md:text-right">
                    <Link
                      href={`/admin/users/${user.id}`}
                      className="font-semibold text-primary underline-offset-4 hover:underline"
                    >
                      {t("view")}
                    </Link>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </Card>
      )}

      <Pagination
        page={result.page}
        pageSize={result.pageSize}
        totalCount={Number(result.totalCount)}
        pathname="/admin/users"
        query={{ search: filters.search, role: filters.role, status: filters.status }}
      />
    </div>
  );
}
