import { History } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Pagination } from "@/components/shared/pagination";
import { Card } from "@/components/ui/card";
import { formatDateTime } from "@/lib/format-date";
import { formatIndianPhone } from "@/lib/format-phone";
import { getAuditLog } from "../queries/admin-queries";

export async function AuditList({ page }: { page?: number }) {
  const [result, t, tCommon, locale] = await Promise.all([
    getAuditLog(page),
    getTranslations("admin.audit"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result) return <EmptyState title={tCommon("noPermission")} />;
  if (result.items.length === 0) return <EmptyState icon={<History />} title={t("empty")} />;

  return (
    <div className="flex flex-col gap-4">
      <Card className="divide-y divide-border">
        {result.items.map((item) => (
          <div key={item.id} className="flex flex-col gap-1 p-4 sm:flex-row sm:items-start sm:gap-4">
            <span className="w-44 shrink-0 text-sm text-muted-foreground">
              {formatDateTime(item.occurredAt, locale)}
            </span>
            <div className="flex min-w-0 flex-1 flex-col gap-1">
              <p className="text-sm">
                <code className="rounded bg-background px-1.5 py-0.5 font-semibold">{item.action}</code>{" "}
                <span className="text-muted-foreground">
                  {t("who")}: {item.actorPhone ? formatIndianPhone(item.actorPhone) : item.actorRole}
                </span>
              </p>
              {item.changes !== "{}" && (
                <code className="block truncate text-xs text-muted-foreground" title={item.changes}>
                  {item.changes}
                </code>
              )}
            </div>
          </div>
        ))}
      </Card>
      <Pagination
        page={result.page}
        pageSize={result.pageSize}
        totalCount={Number(result.totalCount)}
        pathname="/admin/audit"
      />
    </div>
  );
}
