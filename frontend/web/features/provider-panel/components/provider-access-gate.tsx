import { Ban, ClipboardCheck } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import type { ReactNode } from "react";
import { EmptyState } from "@/components/shared/empty-state";
import { FormMessage } from "@/components/shared/form-message";
import { buttonVariants } from "@/components/ui/button";
import { requireSession } from "@/features/auth/server";
import { ONBOARDING_PATH } from "@/features/provider-onboarding";
import { Link, redirect } from "@/i18n/navigation";
import { PROVIDER_PANEL_PATH } from "../lib/paths";
import { getProviderDashboard } from "../queries/get-dashboard";

/**
 * Opens the professional panel for approved providers; others are pointed to registration. A suspended professional
 * gets in with a notice, to finish the work they accepted (ApprovedOnly closes the other pages). This is for the
 * UI: every provider API call checks the permission and the approval again.
 */
export async function ProviderAccessGate({ children }: { children: ReactNode }) {
  const [user, locale] = await Promise.all([requireSession(), getLocale()]);
  if (!user) {
    redirect({ href: { pathname: "/login", query: { next: PROVIDER_PANEL_PATH } }, locale });
    return null;
  }

  const [dashboard, t] = await Promise.all([getProviderDashboard(), getTranslations("providerPanel.gate")]);
  const status = dashboard?.profile.status;

  if (status === "approved") return children;

  const reason = dashboard?.profile.suspensionReason;
  if (status === "suspended") {
    return (
      <>
        <div className="mb-6">
          <FormMessage tone="error">
            <span className="block font-semibold">{t("suspendedNoticeTitle")}</span>
            {t("suspendedNoticeText")} {reason ? t("suspendedReason", { reason }) : t("suspendedText")}
          </FormMessage>
        </div>
        {children}
      </>
    );
  }

  if (status === "deactivated") {
    return (
      <EmptyState
        icon={<Ban />}
        title={t("suspendedTitle")}
        text={reason ? t("suspendedReason", { reason }) : t("suspendedText")}
      />
    );
  }

  return (
    <EmptyState
      icon={<ClipboardCheck />}
      title={dashboard ? t("pendingTitle") : t("notStartedTitle")}
      text={dashboard ? t("pendingText") : t("notStartedText")}
      action={
        <Link href={ONBOARDING_PATH} className={buttonVariants({ variant: "primary" })}>
          {dashboard ? t("openRegistration") : t("register")}
        </Link>
      }
    />
  );
}
