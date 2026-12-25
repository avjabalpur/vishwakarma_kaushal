"use client";

import { useTranslations } from "next-intl";
import { useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Button } from "@/components/ui/button";
import { Input } from "@/components/ui/input";
import { Select } from "@/components/ui/select";
import { Textarea } from "@/components/ui/textarea";
import { useMutation } from "@/hooks/use-mutation";
import { isTeamSizeBand, TEAM_SIZE_BANDS, type TeamSizeBand } from "@/lib/team-size";
import { browserApi } from "@/services/api/browser-client";

/**
 * Switches a professional between individual and business (docs/architecture/business-accounts.md). To business: the
 * business name, team size and the admin's confirmation that the owner accepted responsibility for their workers.
 * A reason is required; the professional sees it and the change is audited. Confirmed bookings keep their flow.
 */
export function AccountTypeChange({
  providerId,
  accountType,
  businessName,
}: {
  providerId: string;
  accountType: string;
  businessName: string | null;
}) {
  const t = useTranslations("admin.provider.accountType");
  const tCommon = useTranslations("common");
  const { run, pending, error } = useMutation();
  const toBusiness = accountType !== "business";
  const [open, setOpen] = useState(false);
  const [name, setName] = useState(businessName ?? "");
  const [band, setBand] = useState<TeamSizeBand | "">("");
  const [terms, setTerms] = useState(false);
  const [reason, setReason] = useState("");

  if (!open) {
    return (
      <Button variant="outline" className="self-start" onClick={() => setOpen(true)}>
        {toBusiness ? t("toBusiness") : t("toIndividual")}
      </Button>
    );
  }

  const ready =
    reason.trim().length >= 5 && (!toBusiness || (name.trim().length >= 2 && band !== "" && terms));
  return (
    <form
      className="flex flex-col gap-3"
      onSubmit={(event) => {
        event.preventDefault();
        void run(
          () =>
            browserApi.PUT("/api/v1/admin/providers/{id}/account-type", {
              params: { path: { id: providerId } },
              body: toBusiness
                ? {
                    accountType: "business",
                    businessName: name.trim(),
                    teamSizeBand: band || null,
                    termsConfirmed: terms,
                    reason: reason.trim(),
                  }
                : { accountType: "individual", termsConfirmed: false, reason: reason.trim() },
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
          <label className="flex cursor-pointer items-start gap-3 text-sm">
            <input
              type="checkbox"
              className="mt-0.5 size-4 accent-primary"
              checked={terms}
              onChange={(e) => setTerms(e.target.checked)}
              required
            />
            {t("termsConfirmed")}
          </label>
        </>
      )}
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
        <Button type="submit" loading={pending} disabled={!ready}>
          {toBusiness ? t("confirmBusiness") : t("confirmIndividual")}
        </Button>
        <Button type="button" variant="ghost" disabled={pending} onClick={() => setOpen(false)}>
          {tCommon("cancel")}
        </Button>
      </div>
    </form>
  );
}
