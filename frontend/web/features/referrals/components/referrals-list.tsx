import { Gift } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { InfiniteList } from "@/components/shared/infinite-list";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { formatDate } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { formatIndianPhone } from "@/lib/format-phone";
import { hasNextPage } from "@/lib/paging";
import { getSortOptions } from "@/lib/sort-options";
import { loadReferrals } from "../actions/load-referrals";
import { getReferrals, getReferralSummary, type ReferralFilters } from "../queries/referral-queries";
import type { AdminReferral, AdminReferralReward } from "../types/referral";
import { ReferralAction } from "./referral-actions";
import { ReferralsFilter } from "./referrals-filter";
import { RewardText } from "./reward-text";

const STATUS_BADGE = { pending: "accent", qualified: "success", cancelled: "neutral" } as const;
const REWARD_BADGE = { earned: "accent", paid: "success", used: "success", cancelled: "neutral" } as const;

/** Referrals with their rewards, newest first, and the money still owed. */
export async function ReferralsList({ filters }: { filters: ReferralFilters }) {
  const [result, summary, sortOptions, t, tCommon, locale] = await Promise.all([
    getReferrals(filters),
    getReferralSummary(),
    getSortOptions("referrals"),
    getTranslations("referrals.admin.list"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!result || !summary) return <EmptyState title={tCommon("noPermission")} />;

  return (
    <div className="flex flex-col gap-4">
      <dl className="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
        <SummaryTile label={t("summary.pending")} value={String(summary.pending)} />
        <SummaryTile label={t("summary.qualified")} value={String(summary.qualified)} />
        <SummaryTile
          label={t("summary.cashToPay", { count: Number(summary.cashToPayCount) })}
          value={formatPaise(Number(summary.cashToPayPaise), locale)}
        />
        <SummaryTile
          label={t("summary.credit")}
          value={formatPaise(Number(summary.creditOutstandingPaise), locale)}
        />
      </dl>

      <Card className="p-4">
        <ReferralsFilter initial={filters} sortOptions={sortOptions} />
      </Card>

      {result.items.length === 0 ? (
        <EmptyState icon={<Gift />} title={t("empty")} />
      ) : (
        <InfiniteList
          key={JSON.stringify(filters)}
          className="flex flex-col gap-3"
          hasMore={hasNextPage(result)}
          loadMore={loadReferrals.bind(null, filters)}
        >
          <ReferralItems items={result.items} />
        </InfiniteList>
      )}
    </div>
  );
}

function SummaryTile({ label, value }: { label: string; value: string }) {
  return (
    <Card className="flex flex-col gap-1 p-4">
      <dt className="text-sm text-muted-foreground">{label}</dt>
      <dd className="text-2xl font-bold">{value}</dd>
    </Card>
  );
}

async function ReferralRow({ referral, locale }: { referral: AdminReferral; locale: string }) {
  const t = await getTranslations("referrals.admin.list");
  const status = referral.status as keyof typeof STATUS_BADGE;
  const person = (name: string, phone: string) =>
    name ? `${name} · ${formatIndianPhone(phone)}` : formatIndianPhone(phone);

  return (
    <Card className="flex flex-col gap-3 p-4">
      <div className="flex flex-wrap items-start justify-between gap-2">
        <div className="flex min-w-0 flex-col gap-1 text-sm">
          <span>
            <span className="text-muted-foreground">{t("referrer")}: </span>
            <span className="font-semibold">{person(referral.referrerName, referral.referrerPhone)}</span>
          </span>
          <span>
            <span className="text-muted-foreground">{t("referred")}: </span>
            <span className="font-semibold">{person(referral.referredName, referral.referredPhone)}</span>
          </span>
          <span className="text-xs text-muted-foreground">
            {t("joined", { date: formatDate(referral.createdAt, locale) })}
            {referral.qualifiedAt &&
              ` · ${t("qualifiedOn", { date: formatDate(referral.qualifiedAt, locale) })}`}
            {referral.referrerType &&
              referral.referredType &&
              ` · ${t(`pair.${referral.referrerType}_${referral.referredType}` as "pair.customer_customer")}`}
          </span>
          {referral.cancelReason && (
            <span className="text-xs text-muted-foreground">
              {t("cancelReason", { reason: referral.cancelReason })}
            </span>
          )}
        </div>
        <Badge variant={STATUS_BADGE[status] ?? "neutral"}>
          {t(`statuses.${status}` as "statuses.pending")}
        </Badge>
      </div>

      {referral.rewards.length > 0 && (
        <ul className="flex flex-col gap-2 border-t border-border pt-3">
          {referral.rewards.map((reward) => (
            <RewardRow key={reward.id} reward={reward} />
          ))}
        </ul>
      )}
      {status === "pending" && (
        <div>
          <ReferralAction action={{ kind: "cancel-referral", id: referral.id }} label={t("cancelReferral")} />
        </div>
      )}
    </Card>
  );
}

async function RewardRow({ reward }: { reward: AdminReferralReward }) {
  const t = await getTranslations("referrals.admin.list");
  const status = reward.status as keyof typeof REWARD_BADGE;
  return (
    <li className="flex flex-col gap-2 text-sm">
      <div className="flex flex-wrap items-center gap-2">
        <span className="text-muted-foreground">
          {t(`side.${reward.side === "referrer" ? "referrer" : "referred"}`)}:
        </span>
        <span className="font-medium">
          <RewardText kind={reward.kind} amountPaise={Number(reward.amountPaise)} />
        </span>
        <Badge variant={REWARD_BADGE[status] ?? "neutral"}>
          {t(`rewardStatuses.${status}` as "rewardStatuses.earned")}
        </Badge>
        {reward.note && <span className="text-xs text-muted-foreground">{reward.note}</span>}
      </div>
      {status === "earned" && (
        <div className="flex flex-wrap gap-2">
          {reward.kind === "cash" && (
            <ReferralAction action={{ kind: "pay", id: reward.id }} label={t("markPaid")} />
          )}
          <ReferralAction action={{ kind: "cancel-reward", id: reward.id }} label={t("cancelReward")} />
        </div>
      )}
    </li>
  );
}

/** One page of referrals, as list items: the first page and each page loaded on scroll. */
export async function ReferralItems({ items }: { items: AdminReferral[] }) {
  const locale = await getLocale();
  return items.map((referral) => (
    <li key={referral.id}>
      <ReferralRow referral={referral} locale={locale} />
    </li>
  ));
}
