"use client";

import { useLocale, useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { formatDate } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { isTeamSizeBand, TEAM_SIZE_BANDS, type TeamSizeBand } from "@/lib/team-size";
import { browserApi } from "@/services/api/browser-client";
import type { AccountTypeRequest, BusinessFee, ProviderProfile } from "../types/onboarding";

/**
 * After approval the professional cannot change the account type in the profile; they ask our team here and an admin
 * approves (the switch applies) or rejects it with a reason. Shows the latest request and lets them withdraw a waiting one.
 */
export function AccountTypeRequestCard({
  profile,
  request,
  businessFees,
}: {
  profile: ProviderProfile;
  request: AccountTypeRequest | null;
  businessFees: BusinessFee[];
}) {
  const t = useTranslations("providerOnboarding.accountTypeRequest");
  const tCommon = useTranslations("common");
  const locale = useLocale();
  const { run, pending, error } = useMutation();
  const toBusiness = profile.accountType !== "business";
  const target = toBusiness ? "business" : "individual";
  const [open, setOpen] = useState(false);
  const [name, setName] = useState(profile.businessName ?? "");
  const [band, setBand] = useState<TeamSizeBand | "">("");
  const [terms, setTerms] = useState(false);
  const [note, setNote] = useState("");
  const fee = Number(businessFees.find((f) => f.teamSizeBand === band)?.amountPaise ?? 0);

  const summary = (r: AccountTypeRequest) =>
    r.requestedType === "business"
      ? t("businessSummary", {
          name: r.businessName ?? "—",
          size: isTeamSizeBand(r.teamSizeBand) ? tCommon(`teamSize.${r.teamSizeBand}`) : "—",
        })
      : t("individualSummary");

  if (request?.status === "pending") {
    return (
      <div className="flex flex-col gap-3">
        <h2 className="text-lg font-semibold">{t("title")}</h2>
        <p className="text-sm">
          {t("waiting", { date: formatDate(request.createdAt, locale) })} {summary(request)}
        </p>
        {error && <FormMessage tone="error">{error}</FormMessage>}
        <Button
          variant="outline"
          className="self-start"
          loading={pending}
          onClick={() => void run(() => browserApi.DELETE("/api/v1/me/provider/account-type-request"))}
        >
          {t("withdraw")}
        </Button>
      </div>
    );
  }

  const ready = !toBusiness || (name.trim().length >= 2 && band !== "" && terms);
  return (
    <div className="flex flex-col gap-3">
      <h2 className="text-lg font-semibold">{t("title")}</h2>
      <p className="text-sm text-muted-foreground">{t(toBusiness ? "introBusiness" : "introIndividual")}</p>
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
        <Button variant="outline" className="self-start" onClick={() => setOpen(true)}>
          {t(`ask.${target}`)}
        </Button>
      ) : (
        <form
          className="flex flex-col gap-3"
          onSubmit={(event) => {
            event.preventDefault();
            void run(
              () =>
                browserApi.POST("/api/v1/me/provider/account-type-request", {
                  body: toBusiness
                    ? {
                        accountType: "business",
                        businessName: name.trim(),
                        teamSizeBand: band || null,
                        acceptBusinessTerms: terms,
                        note: note.trim() || null,
                      }
                    : { accountType: "individual", acceptBusinessTerms: false, note: note.trim() || null },
                }),
              { onSuccess: () => setOpen(false) },
            );
          }}
        >
          {toBusiness && (
            <>
              <Input
                label={t("businessName")}
                required
                minLength={2}
                maxLength={120}
                value={name}
                onChange={(e) => setName(e.target.value)}
              />
              <Select
                label={t("teamSize")}
                required
                value={band}
                onChange={(e) => setBand(isTeamSizeBand(e.target.value) ? e.target.value : "")}
              >
                <option value="">{t("teamSizePlaceholder")}</option>
                {TEAM_SIZE_BANDS.map((b) => (
                  <option key={b} value={b}>
                    {tCommon(`teamSize.${b}`)}
                  </option>
                ))}
              </Select>
              {band !== "" && (
                <p className="text-sm text-muted-foreground">
                  {t("businessFee", { amount: formatPaise(fee, locale) })}
                </p>
              )}
              <label className="flex cursor-pointer items-start gap-3 text-sm">
                <input
                  type="checkbox"
                  className="mt-0.5 size-4 accent-primary"
                  checked={terms}
                  onChange={(e) => setTerms(e.target.checked)}
                  required
                />
                {t("terms")}
              </label>
            </>
          )}
          <Textarea
            label={t("note")}
            hint={t("noteHint")}
            maxLength={500}
            rows={2}
            value={note}
            onChange={(e) => setNote(e.target.value)}
          />
          {error && <FormMessage tone="error">{error}</FormMessage>}
          <div className="flex flex-wrap gap-2">
            <Button type="submit" loading={pending} disabled={!ready}>
              {t("send")}
            </Button>
            <Button type="button" variant="ghost" disabled={pending} onClick={() => setOpen(false)}>
              {tCommon("cancel")}
            </Button>
          </div>
        </form>
      )}
    </div>
  );
}
