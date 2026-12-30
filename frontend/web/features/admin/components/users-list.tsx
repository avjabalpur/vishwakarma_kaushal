import { Users } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { formatDate } from "@/lib/format-date";
import { formatIndianPhone } from "@/lib/format-phone";
import { hasNextPage } from "@/lib/paging";
import type { ListParams } from "@/lib/list-query";
import { getSortOptions } from "@/lib/sort-options";
import { loadAdminUsers } from "../actions/load-admin-lists";
import { SUPER_ADMIN_ROLE } from "../lib/access";
import { getAdminUsers, getRoles } from "../queries/admin-queries";
import type { AdminUserListItem } from "../types/admin";
import { UsersFilter } from "./users-filter";

export type UserFilters = ListParams & { role?: string; status?: string };

/** Filterable list of users; further pages load on scroll. Table on wide screens, cards on phones. */
export async function UsersList({ filters }: { filters: UserFilters }) {
  const [result, roles, sortOptions, t, tCommon] = await Promise.all([
    getAdminUsers(filters),
    getRoles(),
    getSortOptions("users"),
    getTranslations("admin.users"),
    getTranslations("common"),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  const roleNames = Object.fromEntries((roles ?? []).map((r) => [r.code, r.name]));

  return (
    <div className="flex flex-col gap-5">
      <Card className="p-4">
        <UsersFilter
          roles={(roles ?? []).map((r) => ({ code: r.code, name: r.name }))}
          initial={filters}
          sortOptions={sortOptions}
        />
      </Card>

      {result.items.length === 0 ? (
        <EmptyState icon={<Users />} title={t("empty")} />
      ) : (
        <Card className="overflow-hidden">
          <InfiniteList
            key={JSON.stringify(filters)}
            className="w-full text-left text-sm"
            hasMore={hasNextPage(result)}
            loadMore={loadAdminUsers.bind(null, filters, roleNames)}
            table={{
              bodyClassName: "divide-y divide-border",
              head: (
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
              ),
            }}
          >
            <UserItems items={result.items} roleNames={roleNames} />
          </InfiniteList>
        </Card>
      )}
    </div>
  );
}

/** One page of users, as table rows: the first page and each page loaded on scroll. */
export async function UserItems({
  items,
  roleNames,
}: {
  items: AdminUserListItem[];
  roleNames: Record<string, string>;
}) {
  const [t, locale] = await Promise.all([getTranslations("admin.users"), getLocale()]);
  const statusLabel = (status: string) =>
    status === "active" || status === "blocked" || status === "deleted" ? t(`statuses.${status}`) : status;
  return items.map((user) => (
    <tr key={user.id} className="flex flex-col gap-1 px-4 py-3 md:table-row md:px-0 md:py-0">
      <td className="font-semibold whitespace-nowrap md:px-4 md:py-3">{formatIndianPhone(user.phone)}</td>
      <td className="text-muted-foreground md:px-4 md:py-3">{user.displayName ?? "—"}</td>
      <td className="md:px-4 md:py-3">
        <span className="flex flex-wrap gap-1">
          {user.roles.map((role) => (
            <Badge key={role} variant={role === "admin" || role === SUPER_ADMIN_ROLE ? "accent" : "neutral"}>
              {roleNames[role] ?? role}
            </Badge>
          ))}
        </span>
      </td>
      <td className="md:px-4 md:py-3">
        <Badge variant={user.status === "active" ? "success" : "danger"}>{statusLabel(user.status)}</Badge>
      </td>
      <td className="text-muted-foreground md:px-4 md:py-3">{formatDate(user.lastLoginAt, locale)}</td>
      <td className="md:px-4 md:py-3 md:text-right">
        <Link
          href={`/admin/users/${user.id}`}
          className="tap-area font-semibold text-primary underline-offset-4 hover:underline"
        >
          {t("view")}
        </Link>
      </td>
    </tr>
  ));
}
