"use client";

import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { formatDate } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { browserApi } from "@/services/api/browser-client";
import { paiseToRupees, rupeesToPaise } from "../lib/steps";
import type { ProviderProfile, VisitFeeRequest } from "../types/onboarding";

/**
 * After approval the visit charge cannot be edited directly: the professional asks our team with a reason and an admin
 * approves (new bookings use the new charge) or rejects it. Shows the current charge and the latest request.
 */
export function VisitFeeRequestCard({
  profile,
  request,
}: {
  profile: ProviderProfile;
  request: VisitFeeRequest | null;
}) {
  const t = useTranslations("providerOnboarding.visitFee");
  const tCommon = useTranslations("common");
  const locale = useLocale();
  const { run, pending, error } = useMutation();
  const [open, setOpen] = useState(false);
  const [fee, setFee] = useState(paiseToRupees(profile.visitFeePaise));
  const [waivedAbove, setWaivedAbove] = useState(paiseToRupees(profile.visitFeeWaivedAbovePaise));
  const [reason, setReason] = useState("");
  const hasFee = fee.trim() !== "";

  const money = (paise: number | string) => formatPaise(Number(paise), locale);
  const describe = (
    amount: number | string | null | undefined,
    waiver: number | string | null | undefined,
  ) =>
    amount == null
      ? t("free")
      : waiver == null
        ? t("amount", { fee: money(amount) })
        : t("amountWithWaiver", { fee: money(amount), waiver: money(waiver) });

  return (
    <div className="flex flex-col gap-3 rounded-(--radius-card) border border-border bg-surface p-4">
      <div>
        <h2 className="font-semibold">{t("title")}</h2>
        <p className="text-sm">
          {t("current")}{" "}
          <span className="font-medium">
            {describe(profile.visitFeePaise, profile.visitFeeWaivedAbovePaise)}
          </span>
        </p>
      </div>

      {request?.status === "pending" ? (
        <>
          <p className="text-sm">
            {t("waiting", { date: formatDate(request.createdAt, locale) })}{" "}
            <span className="font-medium">{describe(request.visitFeePaise, request.waivedAbovePaise)}</span>
          </p>
          {error && <FormMessage tone="error">{error}</FormMessage>}
          <Button
            variant="outline"
            className="self-start"
            loading={pending}
            onClick={() => void run(() => browserApi.DELETE("/api/v1/me/provider/visit-fee-request"))}
          >
            {t("withdraw")}
          </Button>
        </>
      ) : (
        <>
          {request?.status === "rejected" && (
            <FormMessage tone="error">
              {t("rejected", {
                date: formatDate(request.decidedAt, locale),
                reason: request.decisionReason ?? "—",
              })}
            </FormMessage>
          )}
          {request?.status === "approved" && request.decidedAt && (
            <p className="text-sm text-muted-foreground">
              {t("approved", { date: formatDate(request.decidedAt, locale) })}
            </p>
          )}
          {!open ? (
            <>
              <p className="text-sm text-muted-foreground">{t("lockedHelp")}</p>
              <Button variant="outline" className="self-start" onClick={() => setOpen(true)}>
                {t("ask")}
              </Button>
            </>
          ) : (
            <form
              className="flex flex-col gap-3"
              onSubmit={(event) => {
                event.preventDefault();
                void run(
                  () =>
                    browserApi.POST("/api/v1/me/provider/visit-fee-request", {
                      body: {
                        visitFeePaise: hasFee ? rupeesToPaise(fee) : null,
                        waivedAbovePaise:
                          hasFee && waivedAbove.trim() !== "" ? rupeesToPaise(waivedAbove) : null,
                        reason: reason.trim(),
                      },
                    }),
                  { onSuccess: () => setOpen(false) },
                );
              }}
            >
              <div className="grid gap-3 sm:grid-cols-2">
                <Input
                  label={t("newFee")}
                  hint={t("feeHint")}
                  type="number"
                  inputMode="numeric"
                  min={1}
                  max={100000}
                  value={fee}
                  onChange={(e) => setFee(e.target.value)}
                />
                <Input
                  label={t("waivedAbove")}
                  hint={t("waivedAboveHint")}
                  type="number"
                  inputMode="numeric"
                  min={1}
                  max={10000000}
                  value={waivedAbove}
                  disabled={!hasFee}
                  onChange={(e) => setWaivedAbove(e.target.value)}
                />
              </div>
              <Textarea
                label={t("reason")}
                hint={t("reasonHint")}
                required
                minLength={5}
                maxLength={500}
                rows={2}
                value={reason}
                onChange={(e) => setReason(e.target.value)}
              />
              <p className="text-sm text-muted-foreground">{t("bookingsNote")}</p>
              {error && <FormMessage tone="error">{error}</FormMessage>}
              <div className="flex flex-wrap gap-2">
                <Button type="submit" loading={pending} disabled={reason.trim().length < 5}>
                  {t("send")}
                </Button>
                <Button type="button" variant="ghost" disabled={pending} onClick={() => setOpen(false)}>
                  {tCommon("cancel")}
                </Button>
              </div>
            </form>
          )}
        </>
      )}
    </div>
  );
}
