import { Ban, HandCoins, ReceiptIndianRupee, TriangleAlert, Wallet } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { ListToolbar } from "@/components/shared/list-toolbar";
import { StatCard } from "@/components/shared/stat-card";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { cn } from "@/lib/cn";
import { formatDate } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import { keepListQuery } from "@/lib/list-query";
import { hasNextPage } from "@/lib/paging";
import { getSortOptions } from "@/lib/sort-options";
import { loadCommissionBalances } from "../actions/load-commission";
import { ADMIN_COMMISSION_PATH, adminCommissionPath } from "../lib/paths";
import {
  getCommissionBalances,
  getCommissionMonths,
  getCommissionTotals,
  type BalanceFilters,
} from "../queries/get-commission";
import { BALANCE_FILTERS, type CommissionBalanceItem, type CommissionMonth } from "../types/commission";

/**
 * The platform's commission for admins: totals, the last six months, and professionals with a balance or a block
 * (filter, search and sort in the URL), most overdue first. Each opens that professional's ledger.
 */
export async function AdminCommissionList({ filters }: { filters: BalanceFilters }) {
  const [result, totals, months, sortOptions, t, tCommon, locale] = await Promise.all([
    getCommissionBalances(filters),
    getCommissionTotals(),
    getCommissionMonths(),
    getSortOptions("commissionBalances"),
    getTranslations("commission"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result || !totals) return <EmptyState title={tCommon("noPermission")} />;

  const money = (paise: number | string) => formatPaise(Number(paise), locale);
  const keep = keepListQuery(filters);
  const chip = (active: boolean) =>
    cn(
      "inline-flex h-9 pointer-coarse:h-11 items-center rounded-full border px-3 text-sm font-medium",
      active
        ? "border-primary bg-primary text-primary-foreground"
        : "border-border bg-surface hover:bg-background",
    );

  return (
    <div className="flex flex-col gap-6">
      <div className="grid grid-cols-2 gap-3 sm:gap-4 xl:grid-cols-4">
        <StatCard label={t("admin.totals.owed")} value={money(totals.owedPaise)} icon={<Wallet />} />
        <StatCard
          label={t("admin.totals.overdue")}
          value={money(totals.overduePaise)}
          icon={<TriangleAlert />}
          href={`${ADMIN_COMMISSION_PATH}?filter=overdue`}
          highlight={Number(totals.overduePaise) > 0}
        />
        <StatCard
          label={t("admin.totals.blocked")}
          value={Number(totals.blockedCount)}
          icon={<Ban />}
          href={`${ADMIN_COMMISSION_PATH}?filter=blocked`}
        />
        <StatCard
          label={t("admin.totals.credit")}
          value={money(totals.creditPaise)}
          icon={<HandCoins />}
          href={`${ADMIN_COMMISSION_PATH}?filter=credit`}
        />
      </div>

      {months && months.length > 0 && <MonthsTable months={months} />}

      <section aria-labelledby="balances" className="flex flex-col gap-3">
        <h2 id="balances" className="text-lg font-bold">
          {t("admin.balancesTitle")}
        </h2>
        <Card className="flex flex-col gap-4 p-4">
          <div className="flex flex-wrap gap-2">
            {[undefined, ...BALANCE_FILTERS].map((value) => (
              <Link
                key={value ?? "all"}
                href={{ pathname: ADMIN_COMMISSION_PATH, query: value ? { ...keep, filter: value } : keep }}
                className={chip(filters.filter === value)}
                aria-current={filters.filter === value ? "true" : undefined}
              >
                {value ? t(`admin.filters.${value}`) : tCommon("all")}
              </Link>
            ))}
          </div>
          <ListToolbar
            pathname={ADMIN_COMMISSION_PATH}
            keep={{ filter: filters.filter }}
            initial={filters}
            sortOptions={sortOptions}
            defaultLabel={tCommon("sort.overdueHigh")}
            searchHint={tCommon("searchHints.commissionBalances")}
          />
        </Card>
        {result.items.length === 0 ? (
          <EmptyState icon={<ReceiptIndianRupee />} title={t("admin.empty")} />
        ) : (
          <InfiniteList
            key={JSON.stringify(filters)}
            className="flex flex-col gap-3"
            hasMore={hasNextPage(result)}
            loadMore={loadCommissionBalances.bind(null, filters)}
          >
            <BalanceItems items={result.items} />
          </InfiniteList>
        )}
      </section>
    </div>
  );
}

/** One page of professionals on the balance list, as list items. */
export async function BalanceItems({ items }: { items: CommissionBalanceItem[] }) {
  const [t, locale] = await Promise.all([getTranslations("commission"), getLocale()]);
  const money = (paise: number | string) => formatPaise(Number(paise), locale);
  return items.map((item) => {
    const balance = Number(item.balancePaise);
    const overdue = Number(item.overduePaise);
    return (
      <li key={item.providerId}>
        <Link
          href={adminCommissionPath(item.providerId)}
          className="block rounded-(--radius-card) transition hover:-translate-y-0.5"
        >
          <Card className="flex flex-col gap-2 p-4 sm:flex-row sm:items-center sm:justify-between">
            <div className="flex flex-col gap-1">
              <span className="font-semibold">{item.businessName ?? item.name ?? t("admin.unnamed")}</span>
              <span className="text-sm text-muted-foreground">
                {[item.businessName ? item.name : null, formatIndianPhone(item.phone)]
                  .filter(Boolean)
                  .join(" · ")}
              </span>
              <div className="flex flex-wrap gap-2">
                <Badge>
                  {t(`admin.accountType.${item.accountType === "business" ? "business" : "individual"}`)}
                </Badge>
                {item.blockedAt && (
                  <Badge variant="danger">
                    {t("admin.blockedSince", { date: formatDate(item.blockedAt, locale) })}
                  </Badge>
                )}
              </div>
            </div>
            <dl className="flex gap-6 text-sm sm:text-right">
              <div className="flex flex-col">
                <dt className="text-muted-foreground">{balance < 0 ? t("admin.weOwe") : t("admin.owes")}</dt>
                <dd className="font-semibold tabular-nums">{money(Math.abs(balance))}</dd>
              </div>
              <div className="flex flex-col">
                <dt className="text-muted-foreground">{t("summary.overdue")}</dt>
                <dd className={cn("font-semibold tabular-nums", overdue > 0 && "text-danger-strong")}>
                  {money(overdue)}
                </dd>
              </div>
            </dl>
          </Card>
        </Link>
      </li>
    );
  });
}

/** The last months, newest first: what was charged, credited, collected, paid out and waived. */
async function MonthsTable({ months }: { months: CommissionMonth[] }) {
  const [t, locale] = await Promise.all([getTranslations("commission.admin.months"), getLocale()]);
  const money = (paise: number | string) => formatPaise(Number(paise), locale);
  const monthName = (month: string) =>
    new Intl.DateTimeFormat(locale === "hi" ? "hi-IN" : "en-IN", {
      month: "short",
      year: "numeric",
      timeZone: "UTC",
    }).format(new Date(`${month}-01T00:00:00Z`));
  const columns = [
    ["bookings", (m: CommissionMonth) => String(Number(m.bookings))],
    ["work", (m: CommissionMonth) => money(m.workPaise)],
    ["commission", (m: CommissionMonth) => money(m.commissionPaise)],
    ["credits", (m: CommissionMonth) => money(m.creditsPaise)],
    ["collected", (m: CommissionMonth) => money(m.collectedPaise)],
    ["paidOut", (m: CommissionMonth) => money(m.paidOutPaise)],
    ["waived", (m: CommissionMonth) => money(m.waivedPaise)],
  ] as const;

  return (
    <section aria-labelledby="months" className="flex flex-col gap-3">
      <h2 id="months" className="text-lg font-bold">
        {t("title")}
      </h2>
      <Card className="overflow-x-auto">
        <table className="w-full min-w-xl text-sm">
          <caption className="sr-only">{t("title")}</caption>
          <thead className="border-b border-border text-left text-muted-foreground">
            <tr>
              <th scope="col" className="p-3 font-medium">
                {t("month")}
              </th>
              {columns.map(([key]) => (
                <th key={key} scope="col" className="p-3 text-right font-medium">
                  {t(key)}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-border">
            {months.map((m) => (
              <tr key={m.month}>
                <th scope="row" className="p-3 text-left font-medium whitespace-nowrap">
                  {monthName(m.month)}
                </th>
                {columns.map(([key, value]) => (
                  <td key={key} className="p-3 text-right whitespace-nowrap tabular-nums">
                    {value(m)}
                  </td>
                ))}
              </tr>
            ))}
          </tbody>
        </table>
      </Card>
    </section>
  );
}
