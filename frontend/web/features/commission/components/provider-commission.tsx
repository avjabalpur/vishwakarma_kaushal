import { ReceiptIndianRupee, SearchX } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { ListToolbar } from "@/components/shared/list-toolbar";
import { Card } from "@/components/ui/card";
import { cn } from "@/lib/cn";
import { formatDate } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import type { ListParams } from "@/lib/list-query";
import { hasNextPage } from "@/lib/paging";
import { getSortOptions } from "@/lib/sort-options";
import { loadMyLedger } from "../actions/load-commission";
import { PROVIDER_PAYMENTS_PATH } from "../lib/paths";
import { getMyCommission, getMyLedger } from "../queries/get-commission";
import { FeeRuleText } from "./fee-rule-text";
import { LedgerItems } from "./ledger-items";

/**
 * "Payments to the platform": what the professional owes (or is owed), what is overdue, when the next amount is due,
 * how to pay, the fee rule, and every entry. Search and sort are in the URL. Reads the session: render inside <Suspense>.
 */
export async function ProviderCommission({ list }: { list: ListParams }) {
  const [summary, ledger, sortOptions, t, tCommon, locale] = await Promise.all([
    getMyCommission(),
    getMyLedger(list),
    getSortOptions("ledger"),
    getTranslations("commission"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!summary || !ledger) return <EmptyState title={t("unavailable")} />;

  const money = (paise: number | string) => formatPaise(Number(paise), locale);
  const balance = Number(summary.balancePaise);
  const overdue = Number(summary.overduePaise);
  const filtered = Boolean(list.search || list.sort);

  return (
    <div className="flex flex-col gap-6">
      {summary.blocked && (
        <p
          role="alert"
          className="rounded-(--radius-card) bg-danger-soft p-4 text-sm font-medium text-danger-strong"
        >
          {t("blocked", { amount: money(overdue) })}
        </p>
      )}

      <div className="grid gap-4 sm:grid-cols-3">
        <Figure
          label={balance < 0 ? t("summary.owedToYou") : t("summary.balance")}
          value={money(Math.abs(balance))}
        />
        <Figure
          label={t("summary.overdue")}
          value={money(overdue)}
          tone={overdue > 0 ? "danger" : undefined}
        />
        <Figure
          label={t("summary.nextDue")}
          value={summary.nextDueOn ? money(summary.nextDuePaise) : "—"}
          note={
            summary.nextDueOn ? t("summary.by", { date: formatDate(summary.nextDueOn, locale) }) : undefined
          }
        />
      </div>

      <Card className="flex flex-col gap-3 p-5">
        <h2 className="text-lg font-bold">{t("howToPay.title")}</h2>
        <p className="text-sm whitespace-pre-line">
          {summary.paymentInstructions?.trim() || t("howToPay.fallback")}
        </p>
        <p className="text-sm text-muted-foreground">{t("howToPay.recorded")}</p>
        <FeeRuleText
          rule={summary.rule}
          className="border-t border-border pt-3 text-sm text-muted-foreground"
        />
      </Card>

      <section aria-labelledby="ledger" className="flex flex-col gap-3">
        <h2 id="ledger" className="text-lg font-bold">
          {t("ledger.title")}
        </h2>
        {(ledger.totalCount > 0 || filtered) && (
          <ListToolbar
            pathname={PROVIDER_PAYMENTS_PATH}
            initial={list}
            sortOptions={sortOptions}
            defaultLabel={tCommon("sort.newest")}
            searchHint={tCommon("searchHints.ledger")}
          />
        )}
        {ledger.items.length === 0 ? (
          filtered ? (
            <EmptyState icon={<SearchX />} title={tCommon("noMatches")} />
          ) : (
            <EmptyState
              icon={<ReceiptIndianRupee />}
              title={t("ledger.empty")}
              text={t("ledger.emptyText")}
            />
          )
        ) : (
          <Card className="px-4">
            <InfiniteList
              key={JSON.stringify(list)}
              className="divide-y divide-border"
              hasMore={hasNextPage(ledger)}
              loadMore={loadMyLedger.bind(null, list)}
            >
              <LedgerItems items={ledger.items} />
            </InfiniteList>
          </Card>
        )}
      </section>
    </div>
  );
}

/** A labelled money figure. */
export function Figure({
  label,
  value,
  note,
  tone,
}: {
  label: string;
  value: string;
  note?: string;
  tone?: "danger";
}) {
  return (
    <Card className={cn("flex flex-col gap-1 p-4", tone === "danger" && "border-danger/40 bg-danger-soft")}>
      <span className="text-sm text-muted-foreground">{label}</span>
      <span className={cn("text-2xl font-bold tabular-nums", tone === "danger" && "text-danger-strong")}>
        {value}
      </span>
      {note && <span className="text-sm text-muted-foreground">{note}</span>}
    </Card>
  );
}
