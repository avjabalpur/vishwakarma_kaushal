import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Card } from "@/components/ui/card";
import { getCurrentUser } from "@/features/auth/server";
import { JoiningTerms } from "@/features/settings/server";
import { citiesOf } from "@/features/catalog";
import { getRegions } from "@/features/catalog/server";
import { redirect } from "@/i18n/navigation";
import { currentStep, lockedStatus, ONBOARDING_PATH, stepDone } from "../lib/steps";
import { getOnboardingState } from "../queries/get-onboarding";
import { getServiceChoices } from "../queries/get-service-choices";
import { ONBOARDING_STEPS, type OnboardingState, type OnboardingStep } from "../types/onboarding";
import { ApplicationStatusCard, ChangesRequestedBanner } from "./application-status-card";
import { CommunityForm } from "./community-form";
import { DocumentsForm } from "./documents-form";
import { OnboardingStepper } from "./onboarding-stepper";
import { ProfileForm } from "./profile-form";
import { ProfilePhoto } from "./profile-photo";
import { ReviewSubmit } from "./review-submit";
import { ServicesForm } from "./services-form";
import { VisitFeeForm } from "./visit-fee-form";
import { VisitFeeRequestCard } from "./visit-fee-request";
import { StartForm } from "./start-form";

/** Professional registration: start, then a five-step wizard, then the application's status. */
export async function OnboardingView({ requestedStep }: { requestedStep?: string }) {
  const [user, state, locale, t, tCommon] = await Promise.all([
    getCurrentUser(),
    getOnboardingState(),
    getLocale(),
    getTranslations("providerOnboarding"),
    getTranslations("common"),
  ]);
  if (!user) {
    redirect({ href: { pathname: "/login", query: { next: ONBOARDING_PATH } }, locale });
    return null;
  }
  if (!state) return <EmptyState title={tCommon("tryAgain")} />;

  if (!state.started) {
    return (
      <Card className="flex flex-col gap-5 p-6">
        <h2 className="text-xl font-bold">{t("start.heading")}</h2>
        <p>{t("start.eligibility")}</p>
        <div>
          <p className="mb-2 font-semibold">{t("start.needTitle")}</p>
          <ul className="list-inside list-disc space-y-1 text-sm text-muted-foreground">
            <li>{t("start.need.aadhaar")}</li>
            <li>{t("start.need.community")}</li>
            <li>{t("start.need.skills")}</li>
          </ul>
        </div>
        <JoiningTerms />
        <StartForm defaultName={user.displayName ?? ""} />
      </Card>
    );
  }

  if (lockedStatus(state)) return <ApplicationStatusCard state={state} />;

  const step = currentStep(state, requestedStep);
  return (
    <div className="flex flex-col gap-6">
      {state.application?.status === "changes_requested" && (
        <ChangesRequestedBanner reason={state.application.decisionReason} />
      )}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-[16rem_minmax(0,1fr)]">
        <aside className="lg:sticky lg:top-24 lg:self-start">
          <OnboardingStepper state={state} current={step} />
        </aside>
        <Card className="flex flex-col gap-5 p-5 sm:p-6">
          <StepContent step={step} state={state} locale={locale} />
        </Card>
      </div>
    </div>
  );
}

async function StepContent({
  step,
  state,
  locale,
}: {
  step: OnboardingStep;
  state: OnboardingState;
  locale: string;
}) {
  const t = await getTranslations("providerOnboarding");
  const heading = (title: string, help?: string) => (
    <div className="flex flex-col gap-1">
      <h2 className="text-xl font-bold">{title}</h2>
      {help && <p className="text-sm text-muted-foreground">{help}</p>}
    </div>
  );

  switch (step) {
    case "profile": {
      const regions = await getRegions("providers");
      return (
        <>
          {heading(t("profile.heading"))}
          <ProfilePhoto profile={state.profile!} />
          <ProfileForm
            profile={state.profile!}
            cities={citiesOf(regions, locale)}
            businessFees={state.businessFees ?? []}
          />
        </>
      );
    }
    case "services": {
      const trades = await getServiceChoices(state);
      return (
        <>
          {heading(t("services.heading"), t("services.help"))}
          {state.profile &&
            (state.profile.status === "onboarding" ? (
              <VisitFeeForm profile={state.profile} />
            ) : (
              <VisitFeeRequestCard profile={state.profile} request={state.visitFeeRequest ?? null} />
            ))}
          {trades.length === 0 ? (
            <p className="text-muted-foreground">{t("services.noneInCity")}</p>
          ) : (
            <ServicesForm trades={trades} services={state.services} />
          )}
        </>
      );
    }
    case "community":
      return (
        <>
          {heading(t("community.heading"), t("community.help"))}
          <CommunityForm community={state.community} />
        </>
      );
    case "documents":
      return (
        <>
          {heading(t("documents.heading"), t("documents.help"))}
          <DocumentsForm
            evidenceTypes={state.evidenceTypes}
            documents={state.documents}
            canContinue={state.completion.documents}
          />
        </>
      );
    case "review":
      return (
        <>
          {heading(t("review.heading"), t("review.help"))}
          <ReviewSubmit missing={ONBOARDING_STEPS.filter((s) => s !== "review" && !stepDone(state, s))} />
        </>
      );
  }
}
