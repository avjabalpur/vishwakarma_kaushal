import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { Card } from "@/components/ui/card";
import { citiesOf, groupTrades } from "@/features/catalog";
import { getCategories, getRegions } from "@/features/catalog/server";
import { ProfileForm, ServicesForm } from "@/features/provider-onboarding";
import { getOnboardingState } from "@/features/provider-onboarding/server";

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
    <Card className="p-5 sm:p-6">
      <ProfileForm profile={state.profile} cities={citiesOf(regions, locale)} afterSave="stay" />
    </Card>
  );
}

/** Services and prices in the panel: the registration form, saving in place. */
export async function ProviderServicesEditor() {
  const [state, categories, tCommon] = await Promise.all([
    getOnboardingState(),
    getCategories(),
    getTranslations("common"),
  ]);
  if (!state) return <EmptyState title={tCommon("tryAgain")} />;
  return (
    <Card className="p-5 sm:p-6">
      <ServicesForm trades={groupTrades(categories)} services={state.services} afterSave="stay" />
    </Card>
  );
}
