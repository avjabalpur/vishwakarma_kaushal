import { History } from "lucide-react";
import { getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { Card } from "@/components/ui/card";
import { hasNextPage } from "@/lib/paging";
import { loadAuditLog } from "../actions/load-admin-lists";
import { getAuditLog } from "../queries/admin-queries";
import { AuditItems } from "./audit-items";

/** The audit log, newest first; further pages load as the admin scrolls. */
export async function AuditList() {
  const [result, t, tCommon] = await Promise.all([
    getAuditLog(),
    getTranslations("admin.audit"),
    getTranslations("common"),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;
  if (result.items.length === 0) return <EmptyState icon={<History />} title={t("empty")} />;

  return (
    <Card>
      <InfiniteList className="divide-y divide-border" hasMore={hasNextPage(result)} loadMore={loadAuditLog}>
        <AuditItems items={result.items} />
      </InfiniteList>
    </Card>
  );
}
