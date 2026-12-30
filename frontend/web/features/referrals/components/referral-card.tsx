"use client";

import { Check, Copy, Gift, Share2 } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { Button, buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { formatPaise } from "@/lib/format-money";
import type { MyReferral } from "../types/referral";
import { RewardText } from "./reward-text";

/** The user's invite code and link, what inviting earns now, and what they have earned so far. */
export function ReferralCard({ referral, inviteUrl }: { referral: MyReferral; inviteUrl: string }) {
  const t = useTranslations("referrals.card");
  const locale = useLocale();
  const [copied, setCopied] = useState(false);
  const message = t("shareText", { code: referral.code, url: inviteUrl });

  const copy = async () => {
    await navigator.clipboard.writeText(inviteUrl);
    setCopied(true);
    setTimeout(() => setCopied(false), 2000);
  };
  const share = async () => {
    if (navigator.share) {
      await navigator.share({ text: message }).catch(() => undefined);
    } else {
      await copy();
    }
  };

  const credit = Number(referral.creditEarnedPaise);
  const cash = Number(referral.cashEarnedPaise);
  const creditAvailable = Number(referral.creditAvailablePaise);

  return (
    <Card className="flex flex-col gap-4 p-5 sm:p-6">
      <div className="flex items-start gap-3">
        <span className="flex size-10 shrink-0 items-center justify-center rounded-full bg-accent-soft text-accent-foreground">
          <Gift className="size-5" aria-hidden="true" />
        </span>
        <div className="flex flex-col gap-1">
          <h2 className="text-lg font-bold">{t("title")}</h2>
          <p className="text-sm text-muted-foreground">{t("description")}</p>
        </div>
      </div>

      {referral.offers.length > 0 && (
        <ul className="flex flex-col gap-2">
          {referral.offers.map((offer) => (
            <li key={offer.referredType} className="rounded-lg bg-background p-3 text-sm">
              <p className="font-semibold">
                {t(`invite.${offer.referredType === "provider" ? "provider" : "customer"}`)}
              </p>
              <p className="text-muted-foreground">
                {offer.referrerReward !== "none" && (
                  <>
                    {t("youGet")}{" "}
                    <RewardText kind={offer.referrerReward} amountPaise={Number(offer.referrerAmountPaise)} />
                    {offer.referredReward !== "none" && " · "}
                  </>
                )}
                {offer.referredReward !== "none" && (
                  <>
                    {t("theyGet")}{" "}
                    <RewardText kind={offer.referredReward} amountPaise={Number(offer.referredAmountPaise)} />
                  </>
                )}
              </p>
              <p className="mt-1 text-xs text-muted-foreground">
                {t(`when.${offer.referredType === "provider" ? "provider" : "customer"}`)}
              </p>
            </li>
          ))}
        </ul>
      )}

      <div className="flex flex-col gap-2">
        <span className="text-sm text-muted-foreground">{t("yourCode")}</span>
        <span className="font-mono text-2xl font-bold tracking-[0.3em]">{referral.code}</span>
        <span className="font-mono text-sm break-all text-muted-foreground">{inviteUrl}</span>
      </div>
      <div className="flex flex-wrap gap-2">
        <Button onClick={() => void share()}>
          <Share2 className="size-4" aria-hidden="true" />
          {t("share")}
        </Button>
        <a
          href={`https://wa.me/?text=${encodeURIComponent(message)}`}
          target="_blank"
          rel="noopener noreferrer"
          className={buttonVariants({ variant: "outline" })}
        >
          {t("whatsapp")}
        </a>
        <Button variant="ghost" onClick={() => void copy()}>
          {copied ? (
            <Check className="size-4" aria-hidden="true" />
          ) : (
            <Copy className="size-4" aria-hidden="true" />
          )}
          {copied ? t("copied") : t("copy")}
        </Button>
      </div>

      <dl className="grid grid-cols-2 gap-3 border-t border-border pt-4 text-sm sm:grid-cols-4">
        <Stat label={t("stats.invited")} value={String(referral.invited)} />
        <Stat label={t("stats.qualified")} value={String(referral.qualified)} />
        <Stat label={t("stats.credit")} value={formatPaise(credit, locale)} />
        <Stat label={t("stats.cash")} value={formatPaise(cash, locale)} />
      </dl>
      {creditAvailable > 0 && (
        <p className="rounded-lg bg-accent-soft/60 p-3 text-sm">
          {t("creditAvailable", { amount: formatPaise(creditAvailable, locale) })}
        </p>
      )}
    </Card>
  );
}

function Stat({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex flex-col">
      <dt className="text-muted-foreground">{label}</dt>
      <dd className="text-lg font-semibold">{value}</dd>
    </div>
  );
}
