"use client";

import { CheckCircle2, ExternalLink, Trash2, Upload } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { useId, useState } from "react";
import { FormMessage } from "@/components/shared/form-message";
import { Badge } from "@/components/ui/badge";
import { Button, buttonVariants } from "@/components/ui/button";
import { localizedName } from "@/features/catalog";
import { useMutation } from "@/hooks/use-mutation";
import { browserApi } from "@/services/api/browser-client";
import { useGoToNextStep } from "../hooks/use-go-to-next-step";
import { ownDocumentUrl, uploadDocument } from "../lib/upload-document";
import type { EvidenceType, VerificationDocument } from "../types/onboarding";

const MAX_BYTES = 5 * 1024 * 1024;
const ACCEPT = "image/jpeg,image/png,image/webp,application/pdf";

/** One row per evidence type (Aadhaar required, the rest optional). Consent is asked once, before uploading. */
export function DocumentsForm({
  evidenceTypes,
  documents,
  canContinue,
}: {
  evidenceTypes: EvidenceType[];
  documents: VerificationDocument[];
  canContinue: boolean;
}) {
  const t = useTranslations("providerOnboarding");
  const goNext = useGoToNextStep("documents");
  const [consent, setConsent] = useState(documents.length > 0);

  return (
    <div className="flex flex-col gap-5">
      <label className="flex cursor-pointer items-start gap-3 rounded-lg border border-border bg-background p-3 text-sm">
        <input
          type="checkbox"
          className="mt-0.5 size-5 shrink-0 accent-primary"
          checked={consent}
          onChange={(e) => setConsent(e.target.checked)}
        />
        {t("documents.consent")}
      </label>
      <ul className="flex flex-col gap-3">
        {evidenceTypes.map((type) => (
          <DocumentRow
            key={type.code}
            type={type}
            document={documents.find((d) => d.evidenceTypeCode === type.code)}
            consent={consent}
          />
        ))}
      </ul>
      <Button size="lg" className="self-start" disabled={!canContinue} onClick={goNext}>
        {t("next")}
      </Button>
    </div>
  );
}

function DocumentRow({
  type,
  document,
  consent,
}: {
  type: EvidenceType;
  document: VerificationDocument | undefined;
  consent: boolean;
}) {
  const t = useTranslations("providerOnboarding.documents");
  const locale = useLocale();
  const inputId = useId();
  const { run, pending, error } = useMutation();
  const [localError, setLocalError] = useState<string | null>(null);

  function onFile(file: File | undefined) {
    setLocalError(null);
    if (!file) return;
    if (!consent) return setLocalError(t("consentNeeded"));
    if (file.size > MAX_BYTES) return setLocalError(t("tooLarge"));
    void run(() => uploadDocument(type.code, file));
  }

  return (
    <li className="flex flex-col gap-3 rounded-(--radius-card) border border-border bg-surface p-4">
      <div className="flex flex-wrap items-center gap-2">
        <span className="flex-1 font-semibold">{localizedName(type, locale)}</span>
        <Badge variant={type.isRequired ? "accent" : "neutral"}>
          {type.isRequired ? t("required") : t("optional")}
        </Badge>
        {document && (
          <Badge variant="success">
            <CheckCircle2 className="size-3.5" aria-hidden="true" />
            {t("uploaded")}
          </Badge>
        )}
      </div>
      {(locale === "hi" ? (type.helpHi ?? type.helpEn) : type.helpEn) && (
        <p className="text-sm text-muted-foreground">
          {locale === "hi" ? (type.helpHi ?? type.helpEn) : type.helpEn}
        </p>
      )}
      {document?.reviewStatus === "rejected" && document.reviewNote && (
        <FormMessage tone="error">{t("rejectedNote", { note: document.reviewNote })}</FormMessage>
      )}
      <div className="flex flex-wrap gap-2">
        <label
          htmlFor={inputId}
          className={buttonVariants({
            variant: document ? "outline" : "primary",
            size: "sm",
            className: "cursor-pointer",
          })}
        >
          <Upload className="size-4" aria-hidden="true" />
          {pending ? t("uploading") : document ? t("replace") : t("choose")}
        </label>
        <input
          id={inputId}
          type="file"
          accept={ACCEPT}
          className="sr-only"
          disabled={pending}
          onChange={(e) => {
            onFile(e.target.files?.[0]);
            e.target.value = "";
          }}
        />
        {document && (
          <>
            <a
              href={ownDocumentUrl(document.id)}
              target="_blank"
              rel="noopener noreferrer"
              className={buttonVariants({ variant: "ghost", size: "sm" })}
            >
              <ExternalLink className="size-4" aria-hidden="true" />
              {t("view")}
            </a>
            <Button
              variant="ghost"
              size="sm"
              className="text-danger-strong"
              loading={pending}
              onClick={() =>
                run(() =>
                  browserApi.DELETE("/api/v1/me/provider/application/documents/{id}", {
                    params: { path: { id: document.id } },
                  }),
                )
              }
            >
              <Trash2 className="size-4" aria-hidden="true" />
              {t("remove")}
            </Button>
          </>
        )}
      </div>
      {(localError ?? error) && <FormMessage tone="error">{localError ?? error}</FormMessage>}
    </li>
  );
}
