"use client";

import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Badge } from "@/components/ui/badge";
import { Button } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { useMutation } from "@/hooks/use-mutation";
import { formatDate } from "@/lib/format-date";
import { browserApi } from "@/services/api/browser-client";
import { allowedRewards, hasAmount, type Party, type ReferralRule, type RewardKind } from "../types/referral";
import { RewardText } from "./reward-text";

const toRupees = (paise: number) => (paise > 0 ? String(paise / 100) : "");
const toPaise = (rupees: string) => Math.round(Number(rupees || "0") * 100);

/** The four reward rules (who invites → who joins), each switched on and set on its own. */
export function ReferralRulesEditor({ rules }: { rules: ReferralRule[] }) {
  return (
    <div className="grid gap-4 lg:grid-cols-2">
      {rules.map((rule) => (
        <RuleCard key={`${rule.referrerType}-${rule.referredType}`} rule={rule} />
      ))}
    </div>
  );
}

function RuleCard({ rule }: { rule: ReferralRule }) {
  const t = useTranslations("referrals.admin.rules");
  const locale = useLocale();
  const [editing, setEditing] = useState(false);
  const referrer = rule.referrerType as Party;
  const referred = rule.referredType as Party;

  return (
    <Card className="flex flex-col gap-3 p-4 sm:p-5">
      <div className="flex flex-wrap items-start justify-between gap-2">
        <h3 className="font-semibold">{t(`pair.${referrer}_${referred}`)}</h3>
        <Badge variant={rule.isActive ? "success" : "neutral"}>{rule.isActive ? t("on") : t("off")}</Badge>
      </div>
      <p className="text-xs text-muted-foreground">{t(`trigger.${referred}`)}</p>

      {editing ? (
        <RuleForm rule={rule} onDone={() => setEditing(false)} />
      ) : (
        <>
          <dl className="grid gap-2 text-sm sm:grid-cols-2">
            <div>
              <dt className="text-muted-foreground">{t("referrerGets")}</dt>
              <dd className="font-medium">
                <RewardText kind={rule.referrerReward} amountPaise={Number(rule.referrerAmountPaise)} />
              </dd>
            </div>
            <div>
              <dt className="text-muted-foreground">{t("referredGets")}</dt>
              <dd className="font-medium">
                <RewardText kind={rule.referredReward} amountPaise={Number(rule.referredAmountPaise)} />
              </dd>
            </div>
            <div>
              <dt className="text-muted-foreground">{t("monthlyCap")}</dt>
              <dd className="font-medium">
                {rule.monthlyCap ? t("capValue", { count: Number(rule.monthlyCap) }) : t("noCap")}
              </dd>
            </div>
          </dl>
          {rule.referredReward === "fee_waiver" && (
            <p className="text-xs text-muted-foreground">{t("feeWaiverNote")}</p>
          )}
          <div>
            <Button size="sm" variant="outline" onClick={() => setEditing(true)}>
              {t("edit")}
            </Button>
          </div>
          {rule.updatedByName && (
            <p className="text-xs text-muted-foreground">
              {t("updated", {
                name: rule.updatedByName,
                date: formatDate(rule.updatedAt, locale),
              })}
            </p>
          )}
        </>
      )}
    </Card>
  );
}

function RuleForm({ rule, onDone }: { rule: ReferralRule; onDone: () => void }) {
  const t = useTranslations("referrals.admin.rules");
  const { run, pending, error } = useMutation();
  const referrer = rule.referrerType as Party;
  const referred = rule.referredType as Party;

  const [active, setActive] = useState(rule.isActive);
  const [referrerReward, setReferrerReward] = useState(rule.referrerReward as RewardKind);
  const [referrerAmount, setReferrerAmount] = useState(toRupees(Number(rule.referrerAmountPaise)));
  const [referredReward, setReferredReward] = useState(rule.referredReward as RewardKind);
  const [referredAmount, setReferredAmount] = useState(toRupees(Number(rule.referredAmountPaise)));
  const [cap, setCap] = useState(rule.monthlyCap ? String(rule.monthlyCap) : "");

  const amountOk = (kind: string, rupees: string) =>
    !hasAmount(kind) || (Number(rupees) >= 1 && Number(rupees) <= 100000);
  const capOk = cap === "" || (Number.isInteger(Number(cap)) && Number(cap) >= 1 && Number(cap) <= 1000);
  const nothing = referrerReward === "none" && referredReward === "none";
  const valid =
    amountOk(referrerReward, referrerAmount) &&
    amountOk(referredReward, referredAmount) &&
    capOk &&
    !(active && nothing);

  const rewardOptions = (party: Party, isReferred: boolean) =>
    allowedRewards(party, isReferred).map((kind) => (
      <option key={kind} value={kind}>
        {t(`kinds.${kind}`)}
      </option>
    ));

  return (
    <form
      className="flex flex-col gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        if (!valid) return;
        void run(
          () =>
            browserApi.PUT("/api/v1/admin/referral-rules/{referrerType}/{referredType}", {
              params: { path: { referrerType: referrer, referredType: referred } },
              body: {
                isActive: active,
                referrerReward,
                referrerAmountPaise: hasAmount(referrerReward) ? toPaise(referrerAmount) : 0,
                referredReward,
                referredAmountPaise: hasAmount(referredReward) ? toPaise(referredAmount) : 0,
                monthlyCap: cap === "" ? null : Number(cap),
              },
            }),
          { onSuccess: onDone },
        );
      }}
    >
      <div className="grid gap-3 sm:grid-cols-2">
        <Select
          label={t("referrerGets")}
          value={referrerReward}
          onChange={(e) => setReferrerReward(e.target.value as RewardKind)}
        >
          {rewardOptions(referrer, false)}
        </Select>
        {hasAmount(referrerReward) ? (
          <Input
            label={t("amount")}
            prefix="₹"
            type="number"
            inputMode="numeric"
            min={1}
            max={100000}
            required
            value={referrerAmount}
            error={!amountOk(referrerReward, referrerAmount) ? t("amountError") : undefined}
            onChange={(e) => setReferrerAmount(e.target.value)}
          />
        ) : (
          <div className="hidden sm:block" />
        )}
        <Select
          label={t("referredGets")}
          value={referredReward}
          onChange={(e) => setReferredReward(e.target.value as RewardKind)}
        >
          {rewardOptions(referred, true)}
        </Select>
        {hasAmount(referredReward) ? (
          <Input
            label={t("amount")}
            prefix="₹"
            type="number"
            inputMode="numeric"
            min={1}
            max={100000}
            required
            value={referredAmount}
            error={!amountOk(referredReward, referredAmount) ? t("amountError") : undefined}
            onChange={(e) => setReferredAmount(e.target.value)}
          />
        ) : (
          <div className="hidden sm:block" />
        )}
        <Input
          label={t("monthlyCap")}
          hint={t("monthlyCapHint")}
          type="number"
          inputMode="numeric"
          min={1}
          max={1000}
          value={cap}
          error={!capOk ? t("capError") : undefined}
          onChange={(e) => setCap(e.target.value)}
        />
      </div>
      <label className="flex min-h-11 cursor-pointer items-center gap-3">
        <input
          type="checkbox"
          className="size-5 accent-primary"
          checked={active}
          onChange={(e) => setActive(e.target.checked)}
        />
        <span>{t("active")}</span>
      </label>
      {active && nothing && <p className="text-sm text-danger-strong">{t("chooseReward")}</p>}
      {error && <FormMessage tone="error">{error}</FormMessage>}
      <div className="flex flex-wrap gap-2">
        <Button type="submit" size="sm" disabled={!valid || pending}>
          {t("save")}
        </Button>
        <Button type="button" size="sm" variant="ghost" onClick={onDone}>
          {t("cancel")}
        </Button>
      </div>
    </form>
  );
}
