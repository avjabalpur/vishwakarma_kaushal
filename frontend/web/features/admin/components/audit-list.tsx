import { History } from "lucide-react";
import { getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { Card } from "@/components/ui/card";
import { hasNextPage } from "@/lib/paging";
import type { ListParams } from "@/lib/list-query";
import { ListToolbar } from "@/components/shared/list-toolbar";
import { getSortOptions } from "@/lib/sort-options";
import { loadAuditLog } from "../actions/load-admin-lists";
import { getAuditLog } from "../queries/admin-queries";
import { AuditItems } from "./audit-items";

/** The audit log, newest first unless sorted, with search; further pages load as the admin scrolls. */
export async function AuditList({ list }: { list: ListParams }) {
  const [result, sortOptions, t, tCommon] = await Promise.all([
    getAuditLog(list),
    getSortOptions("audit"),
    getTranslations("admin.audit"),
    getTranslations("common"),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;

  return (
    <div className="flex flex-col gap-5">
      <Card className="p-4">
        <ListToolbar
          pathname="/admin/audit"
          initial={list}
          sortOptions={sortOptions}
          searchHint={tCommon("searchHints.audit")}
        />
      </Card>
      {result.items.length === 0 ? (
        <EmptyState icon={<History />} title={t("empty")} />
      ) : (
        <Card>
          <InfiniteList
            key={JSON.stringify(list)}
            className="divide-y divide-border"
            hasMore={hasNextPage(result)}
            loadMore={loadAuditLog.bind(null, list)}
          >
            <AuditItems items={result.items} />
          </InfiniteList>
        </Card>
      )}
    </div>
  );
}
