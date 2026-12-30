import { getLocale, getTranslations } from "next-intl/server";
import { Badge } from "@/components/ui/badge";
import { adminBookingPath, bookingPath } from "@/features/bookings";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDate, formatDateTime } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { toLedgerKind, toLedgerMethod, type LedgerEntry } from "../types/commission";
import { ReverseEntry } from "./reverse-entry";

/**
 * One page of ledger entries, as list items. A positive amount adds to what the professional owes; a negative amount
 * (payment, credit, waiver) reduces it. Admins also see who recorded an entry and may reverse it.
 */
export async function LedgerItems({
  items,
  admin,
}: {
  items: LedgerEntry[];
  admin?: { providerId: string; canManage: boolean };
}) {
  const [t, locale] = await Promise.all([getTranslations("commission"), getLocale()]);
  const money = (paise: number) => formatPaise(paise, locale);

  return items.map((entry) => {
    const kind = toLedgerKind(entry.kind);
    const amount = Number(entry.amountPaise);
    const details = [
      entry.method ? t(`methods.${toLedgerMethod(entry.method)}`) : null,
      entry.reference ? t("ledger.reference", { reference: entry.reference }) : null,
      entry.paidOn ? t("ledger.paidOn", { date: formatDate(entry.paidOn, locale) }) : null,
      kind === "commission" && entry.dueOn
        ? t("ledger.dueOn", { date: formatDate(entry.dueOn, locale) })
        : null,
    ].filter(Boolean);

    return (
      <li key={entry.id} className="flex flex-col gap-1 py-3 text-sm">
        <div className="flex flex-wrap items-start justify-between gap-x-3 gap-y-1">
          <div className="flex flex-wrap items-center gap-2">
            <span className="font-semibold">{t(`kinds.${kind}`)}</span>
            {entry.bookingId && entry.bookingCode && (
              <Link
                href={admin ? adminBookingPath(entry.bookingId) : bookingPath("provider", entry.bookingId)}
                className="tap-area font-mono text-primary underline"
              >
                {entry.bookingCode}
              </Link>
            )}
            {entry.reversed && <Badge>{t("ledger.reversed")}</Badge>}
          </div>
          <span className={cn("font-semibold tabular-nums", amount < 0 && "text-success-strong")}>
            {amount < 0 ? `−${money(-amount)}` : `+${money(amount)}`}
          </span>
        </div>
        <p className="text-muted-foreground">
          {formatDateTime(entry.createdAt, locale)}
          {details.length > 0 && ` · ${details.join(" · ")}`}
        </p>
        {entry.reason && <p className="whitespace-pre-line">{entry.reason}</p>}
        {admin && (
          <p className="text-muted-foreground">
            {entry.recordedByName
              ? t("ledger.recordedBy", { name: entry.recordedByName })
              : t("ledger.bySystem")}
          </p>
        )}
        {admin?.canManage && kind !== "reversal" && !entry.reversed && (
          <ReverseEntry providerId={admin.providerId} entryId={entry.id} />
        )}
      </li>
    );
  });
}
