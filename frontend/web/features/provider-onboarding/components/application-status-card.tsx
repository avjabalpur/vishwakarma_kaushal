import { CheckCircle2, Clock, XCircle } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import type { ReactNode } from "react";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Link } from "@/i18n/navigation";
import { formatDate } from "@/lib/format-date";
import { formatPaise } from "@/lib/format-money";
import { cn } from "@/lib/cn";
import { lockedStatus } from "../lib/steps";
import type { OnboardingState } from "../types/onboarding";
import { ReapplyButton } from "./reapply-button";

type Tone = "info" | "success" | "danger";

function StatusCard({
  tone,
  icon,
  title,
  children,
}: {
  tone: Tone;
  icon: ReactNode;
  title: string;
  children: ReactNode;
}) {
  return (
    <Card
      className={cn(
        "flex flex-col gap-3 p-6",
        tone === "success" && "border-success/40 bg-success-soft",
        tone === "danger" && "border-danger/30",
      )}
    >
      <h2 className="flex items-center gap-2 text-xl font-bold">
        <span
          aria-hidden="true"
          className={cn(
            "[&>svg]:size-6",
            tone === "success"
              ? "text-success-strong"
              : tone === "danger"
                ? "text-danger-strong"
                : "text-primary",
          )}
        >
          {icon}
        </span>
        {title}
      </h2>
      {children}
    </Card>
  );
}

/**
 * The application's state when the provider can't edit it: waiting for review, approved or rejected.
 * Render only when lockedStatus(state) is not null.
 */
export async function ApplicationStatusCard({ state }: { state: OnboardingState }) {
  const [t, locale] = await Promise.all([getTranslations("providerOnboarding.status"), getLocale()]);
  const application = state.application;
  const kind = lockedStatus(state);

  if (kind === "waiting" && application) {
    return (
      <StatusCard
        tone="info"
        icon={<Clock />}
        title={application.status === "submitted" ? t("submittedTitle") : t("underReviewTitle")}
      >
        <p>{t("submittedText")}</p>
        {application.submittedAt && (
          <p className="text-sm text-muted-foreground">
            {t("submittedAt", { date: formatDate(application.submittedAt, locale) })}
          </p>
        )}
        {state.joiningFee && <JoiningFee fee={state.joiningFee} />}
      </StatusCard>
    );
  }

  if (kind === "approved") {
    return (
      <StatusCard tone="success" icon={<CheckCircle2 />} title={t("approvedTitle")}>
        <p>{t("approvedText")}</p>
        {/* The professional panel (feature provider-panel) lives at /provider. */}
        <Link href="/provider" className={buttonVariants({ variant: "primary", className: "self-start" })}>
          {t("openPanel")}
        </Link>
      </StatusCard>
    );
  }

  if (kind === "rejected" && state.lastDecidedApplication) {
    return (
      <StatusCard tone="danger" icon={<XCircle />} title={t("rejectedTitle")}>
        <p>{t("rejectedText")}</p>
        {state.lastDecidedApplication.decisionReason && (
          <p className="text-sm">{t("reason", { reason: state.lastDecidedApplication.decisionReason })}</p>
        )}
        <ReapplyButton />
      </StatusCard>
    );
  }

  return null;
}

/** What the applicant still has to pay, and how; or that it is settled. */
async function JoiningFee({ fee }: { fee: NonNullable<OnboardingState["joiningFee"]> }) {
  const [t, locale] = await Promise.all([getTranslations("providerOnboarding.status.fee"), getLocale()]);
  if (fee.status !== "pending") {
    return (
      <p className="text-sm font-semibold text-success-strong">
        {fee.status === "waived" ? t("waived") : t("received")}
      </p>
    );
  }
  return (
    <div className="flex flex-col gap-1 rounded-lg bg-accent-soft p-4 text-sm">
      <p className="font-semibold">{t("due", { amount: formatPaise(Number(fee.amountPaise), locale) })}</p>
      {fee.requiredBeforeApproval && <p>{t("beforeApproval")}</p>}
      <p className="break-words whitespace-pre-line">
        {fee.paymentInstructions ? t("howToPay", { how: fee.paymentInstructions }) : t("contactSupport")}
      </p>
    </div>
  );
}

/** Banner above the wizard when the reviewers sent the application back. */
export async function ChangesRequestedBanner({ reason }: { reason: string | null }) {
  const t = await getTranslations("providerOnboarding.status");
  return (
    <StatusCard tone="danger" icon={<XCircle />} title={t("changesTitle")}>
      <p>{t("changesText")}</p>
      {reason && <p className="text-sm font-semibold">{t("reason", { reason })}</p>}
    </StatusCard>
  );
}
