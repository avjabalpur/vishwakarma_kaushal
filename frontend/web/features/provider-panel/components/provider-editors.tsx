import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Card } from "@/components/ui/card";
import { citiesOf } from "@/features/catalog";
import { getRegions } from "@/features/catalog/server";
import {
  AccountTypeRequestCard,
  ProfileForm,
  ProfilePhoto,
  ServicesForm,
  VisitFeeForm,
  VisitFeeRequestCard,
} from "@/features/provider-onboarding";
import { getOnboardingState, getServiceChoices } from "@/features/provider-onboarding/server";

/** Profile editing in the panel: the registration form, saving in place. */
export async function ProviderProfileEditor() {
  const [state, regions, locale, tCommon] = await Promise.all([
    getOnboardingState(),
    getRegions("providers"),
    getLocale(),
    getTranslations("common"),
  ]);
  if (!state?.profile) return <EmptyState title={tCommon("tryAgain")} />;
  return (
    <>
      <Card className="p-5 sm:p-6">
        <ProfilePhoto profile={state.profile} />
      </Card>
      <Card className="p-5 sm:p-6">
        <ProfileForm
          profile={state.profile}
          cities={citiesOf(regions, locale)}
          businessFees={state.businessFees ?? []}
          afterSave="stay"
        />
      </Card>
      {state.profile.status !== "onboarding" && (
        <Card className="p-5 sm:p-6">
          <AccountTypeRequestCard
            profile={state.profile}
            request={state.accountTypeRequest ?? null}
            businessFees={state.businessFees ?? []}
          />
        </Card>
      )}
    </>
  );
}

/** Services and prices in the panel: the registration form, saving in place. Only services offered in their city. */
export async function ProviderServicesEditor() {
  const [state, tCommon, t] = await Promise.all([
    getOnboardingState(),
    getTranslations("common"),
    getTranslations("providerOnboarding.services"),
  ]);
  if (!state) return <EmptyState title={tCommon("tryAgain")} />;
  const trades = await getServiceChoices(state);
  return (
    <Card className="flex flex-col gap-5 p-5 sm:p-6">
      {state.profile &&
        (state.profile.status === "onboarding" ? (
          <VisitFeeForm profile={state.profile} />
        ) : (
          <VisitFeeRequestCard profile={state.profile} request={state.visitFeeRequest ?? null} />
        ))}
      {trades.length === 0 ? (
        <p className="text-muted-foreground">{t("noneInCity")}</p>
      ) : (
        <ServicesForm trades={trades} services={state.services} afterSave="stay" />
      )}
    </Card>
  );
}
