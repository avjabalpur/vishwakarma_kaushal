import { ArrowLeft, ReceiptIndianRupee, SearchX } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { ListToolbar } from "@/components/shared/list-toolbar";
import { PageHeader } from "@/components/shared/page-header";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { getCurrentUser } from "@/features/auth/server";
import { Link } from "@/i18n/navigation";
import { formatDate } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import type { ListParams } from "@/lib/list-query";
import { hasNextPage } from "@/lib/paging";
import { getSortOptions } from "@/lib/sort-options";
import { loadAdminLedger } from "../actions/load-commission";
import { ADMIN_COMMISSION_PATH, adminCommissionPath } from "../lib/paths";
import { todayInIndia } from "../lib/today";
import { getAdminLedger, getAdminProviderCommission } from "../queries/get-commission";
import { CorrectionForm } from "./correction-form";
import { FeeRuleText } from "./fee-rule-text";
import { LedgerItems } from "./ledger-items";
import { Figure } from "./provider-commission";
import { RecordMoneyForm } from "./record-money-form";

/**
 * One professional's commission for admins: balance, overdue, next due, block, rule; record a payment or payout,
 * correct, and the ledger with who recorded each entry (each may be reversed). Search and sort are in the URL.
 */
export async function AdminProviderCommission({
  providerId,
  list,
}: {
  providerId: string;
  list: ListParams;
}) {
  const [summary, ledger, user, sortOptions, t, tCommon, locale] = await Promise.all([
    getAdminProviderCommission(providerId),
    getAdminLedger(providerId, list),
    getCurrentUser(),
    getSortOptions("ledger"),
    getTranslations("commission"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!summary || !ledger) return <EmptyState title={t("admin.notFound")} />;

  const canManage = Boolean(user?.permissions.includes("commission.manage"));
  const money = (paise: number | string) => formatPaise(Number(paise), locale);
  const balance = Number(summary.balancePaise);
  const overdue = Number(summary.overduePaise);
  const name = summary.businessName ?? summary.name ?? t("admin.unnamed");
  const filtered = Boolean(list.search || list.sort);

  return (
    <div className="flex flex-col gap-6">
      <Link
        href={ADMIN_COMMISSION_PATH}
        className="inline-flex min-h-11 items-center gap-2 self-start text-sm font-semibold text-primary hover:underline"
      >
        <ArrowLeft aria-hidden="true" className="size-4" />
        {t("admin.back")}
      </Link>
      <PageHeader
        title={name}
        description={[summary.businessName ? summary.name : null, formatIndianPhone(summary.phone)]
          .filter(Boolean)
          .join(" · ")}
      />
      <div className="flex flex-wrap items-center gap-2">
        <Badge>
          {t(`admin.accountType.${summary.accountType === "business" ? "business" : "individual"}`)}
        </Badge>
        {summary.blockedAt && (
          <Badge variant="danger">
            {t("admin.blockedSince", { date: formatDate(summary.blockedAt, locale) })}
          </Badge>
        )}
        <Link
          href={`/admin/providers/${providerId}`}
          className="tap-area text-sm font-semibold text-primary hover:underline"
        >
          {t("admin.openProfile")}
        </Link>
      </div>

      <div className="grid gap-4 sm:grid-cols-3">
        <Figure label={balance < 0 ? t("admin.weOwe") : t("admin.owes")} value={money(Math.abs(balance))} />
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
      <FeeRuleText rule={summary.rule} className="text-sm text-muted-foreground" />

      {canManage && (
        <Card className="flex flex-col gap-3 p-4">
          <h2 className="font-bold">{t("admin.actions")}</h2>
          <div className="flex flex-wrap items-start gap-2">
            <RecordMoneyForm providerId={providerId} kind="payment" today={todayInIndia()} />
            {balance < 0 && <RecordMoneyForm providerId={providerId} kind="payout" today={todayInIndia()} />}
            <CorrectionForm providerId={providerId} />
          </div>
          <p className="text-sm text-muted-foreground">{t("admin.actionsNote")}</p>
        </Card>
      )}

      <section aria-labelledby="ledger" className="flex flex-col gap-3">
        <h2 id="ledger" className="text-lg font-bold">
          {t("ledger.title")}
        </h2>
        {(ledger.totalCount > 0 || filtered) && (
          <ListToolbar
            pathname={adminCommissionPath(providerId)}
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
            <EmptyState icon={<ReceiptIndianRupee />} title={t("ledger.emptyAdmin")} />
          )
        ) : (
          <Card className="px-4">
            <InfiniteList
              key={JSON.stringify(list)}
              className="divide-y divide-border"
              hasMore={hasNextPage(ledger)}
              loadMore={loadAdminLedger.bind(null, providerId, canManage, list)}
            >
              <LedgerItems items={ledger.items} admin={{ providerId, canManage }} />
            </InfiniteList>
          </Card>
        )}
      </section>
    </div>
  );
}
