import { getLocale, getTranslations } from "next-intl/server";
import { Link } from "@/i18n/navigation";
import { formatDateTime } from "@/lib/format-date";
import { formatIndianPhone } from "@/lib/format-phone";
import type { AuditLogItem } from "../types/admin";

/** Admin pages that show one record. */
const RECORD_PAGES: Record<string, string> = {
  user: "/admin/users",
  provider: "/admin/providers",
  verification_application: "/admin/applications",
  booking: "/admin/bookings",
};

/** A name as the API sends it; people without a name come as their phone number. */
const recordName = (name: string) => (/^\+\d+$/.test(name) ? formatIndianPhone(name) : name);

/** One page of the audit log, as list items: the first page and each page loaded on scroll. */
export async function AuditItems({ items }: { items: AuditLogItem[] }) {
  const [t, locale] = await Promise.all([getTranslations("admin.audit"), getLocale()]);
  const recordType = (type: string) =>
    t.has(`records.${type}` as never) ? t(`records.${type}` as never) : type;
  return items.map((item) => (
    <li key={item.id} className="flex flex-col gap-1 p-4 sm:flex-row sm:items-start sm:gap-4">
      <span className="w-44 shrink-0 text-sm text-muted-foreground">
        {formatDateTime(item.occurredAt, locale)}
      </span>
      <div className="flex min-w-0 flex-1 flex-col gap-1">
        <p className="text-sm">
          <code className="rounded bg-background px-1.5 py-0.5 font-semibold wrap-anywhere">
            {item.action}
          </code>{" "}
          <span className="text-muted-foreground">
            {t("who")}: {item.actorPhone ? formatIndianPhone(item.actorPhone) : item.actorRole}
          </span>
        </p>
        <p className="text-sm break-words">
          <span className="text-muted-foreground">{recordType(item.entityType)}: </span>
          {item.entityName && RECORD_PAGES[item.entityType] ? (
            <Link
              href={`${RECORD_PAGES[item.entityType]}/${item.entityId}`}
              className="tap-area font-semibold text-primary underline-offset-4 hover:underline"
            >
              {recordName(item.entityName)}
            </Link>
          ) : (
            <span className="font-semibold">{item.entityName ? recordName(item.entityName) : "—"}</span>
          )}
        </p>
        {item.changes !== "{}" && (
          <code className="block truncate text-xs text-muted-foreground" title={item.changes}>
            {item.changes}
          </code>
        )}
      </div>
    </li>
  ));
}
