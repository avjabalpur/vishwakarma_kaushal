import { CheckCircle2, MapPin } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { Card } from "@/components/ui/card";
import { buttonVariants } from "@/components/ui/button";
import { AddressForm } from "@/features/addresses";
import { getAddresses } from "@/features/addresses/server";
import { AFTER_LOGIN_PATH, CUSTOMER_ONBOARDING_PATH, LOGIN_PATH } from "@/features/auth";
import { requireSession } from "@/features/auth/server";
import { citiesOf, localizedName } from "@/features/catalog";
import { getRegions } from "@/features/catalog/server";
import { MyReferral, WelcomeOffers } from "@/features/referrals/server";
import { Link, redirect } from "@/i18n/navigation";
import { customerStep } from "../lib/steps";
import { AboutForm } from "./about-form";
import { OnboardingProgress } from "./onboarding-progress";

/**
 * A new customer's first visit: about you (name, language, city, terms) → home address (optional) → welcome, with
 * the welcome offers and their invite code. Customers who have finished it are sent to their account. next: the page
 * they came from (a professional they were booking); they go back to it after the address.
 */
export async function CustomerOnboardingView({
  requestedStep,
  next,
}: {
  requestedStep?: string;
  next?: string;
}) {
  const [user, regions, locale, t] = await Promise.all([
    requireSession(),
    getRegions("customers"),
    getLocale(),
    getTranslations("customerOnboarding"),
  ]);
  if (!user) {
    redirect({ href: { pathname: LOGIN_PATH, query: { next: CUSTOMER_ONBOARDING_PATH } }, locale });
    return null;
  }
  const step = customerStep(user.needsOnboarding, requestedStep);
  if (!step) {
    redirect({ href: next ?? AFTER_LOGIN_PATH, locale });
    return null;
  }

  const cities = citiesOf(regions, locale);
  const homeCity = cities.find((c) => c.id === user.homeRegionId);

  return (
    <div className="flex flex-col gap-6">
      <OnboardingProgress current={step} />

      {step === "about" && (
        <Card className="flex flex-col gap-5 p-5 sm:p-6">
          <StepHeading title={t("about.heading")} help={t("about.help")} />
          <AboutForm
            path={CUSTOMER_ONBOARDING_PATH}
            cities={cities}
            displayName={user.displayName ?? ""}
            homeRegionId={user.homeRegionId}
            next={next}
          />
        </Card>
      )}

      {step === "address" && <AddressStep cities={cities} homeRegionId={user.homeRegionId} next={next} />}

      {step === "done" && (
        <>
          <Card className="flex flex-col gap-4 p-5 sm:p-6">
            <div className="flex items-start gap-3">
              <CheckCircle2 className="size-8 shrink-0 text-success-strong" aria-hidden="true" />
              <StepHeading
                title={t("done.heading", { name: user.displayName ?? "" })}
                help={
                  homeCity ? t("done.inCity", { city: localizedName(homeCity, locale) }) : t("done.notServed")
                }
              />
            </div>
            <div className="flex flex-wrap gap-3">
              <Link href="/services" className={buttonVariants({ size: "lg" })}>
                {t("done.findService")}
              </Link>
              <Link href={AFTER_LOGIN_PATH} className={buttonVariants({ variant: "outline", size: "lg" })}>
                {t("done.account")}
              </Link>
            </div>
          </Card>
          <WelcomeOffers />
          <MyReferral />
        </>
      )}
    </div>
  );
}

async function AddressStep({
  cities,
  homeRegionId,
  next,
}: {
  cities: Awaited<ReturnType<typeof citiesOf>>;
  homeRegionId: string | null;
  next?: string;
}) {
  const [addresses, t, locale] = await Promise.all([
    getAddresses(),
    getTranslations("customerOnboarding.address"),
    getLocale(),
  ]);
  const doneHref = next ?? `${CUSTOMER_ONBOARDING_PATH}?step=done`;
  const saved = addresses?.[0];

  return (
    <Card className="flex flex-col gap-5 p-5 sm:p-6">
      <StepHeading title={t("heading")} help={t("help")} />
      {saved ? (
        <>
          <p className="flex items-start gap-2 rounded-lg border border-border bg-background p-4 text-sm">
            <MapPin className="mt-0.5 size-4 shrink-0 text-primary" aria-hidden="true" />
            <span>
              {[
                saved.line1,
                saved.line2,
                saved.landmark,
                locale === "hi" ? (saved.cityNameHi ?? saved.city) : saved.city,
                saved.pincode,
              ]
                .filter(Boolean)
                .join(", ")}
            </span>
          </p>
          <Link href={doneHref} className={buttonVariants({ size: "lg", className: "self-start" })}>
            {t("continue")}
          </Link>
        </>
      ) : (
        <AddressForm
          cities={cities}
          defaultRegionId={homeRegionId}
          nextHref={doneHref}
          submitLabel={t("save")}
          actions={
            <Link href={doneHref} className={buttonVariants({ variant: "ghost", size: "lg" })}>
              {t("skip")}
            </Link>
          }
        />
      )}
    </Card>
  );
}

function StepHeading({ title, help }: { title: string; help: string }) {
  return (
    <div className="flex flex-col gap-1">
      <h2 className="text-xl font-bold">{title}</h2>
      <p className="text-muted-foreground">{help}</p>
    </div>
  );
}
