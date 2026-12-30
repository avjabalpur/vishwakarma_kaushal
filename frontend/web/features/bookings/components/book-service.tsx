import { Award, CalendarX } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { Badge } from "@/components/ui/badge";
import { AddressForm, addressText, knownAddressLabel } from "@/features/addresses";
import { getAddresses } from "@/features/addresses/server";
import { CUSTOMER_ONBOARDING_PATH, LOGIN_PATH } from "@/features/auth";
import { requireSession } from "@/features/auth/server";
import { citiesOf } from "@/features/catalog";
import { getRegions } from "@/features/catalog/server";
import { providerProfilePath } from "@/features/portfolio";
import { ProviderAvatar, providerNames } from "@/features/providers";
import { RatingSummary } from "@/features/reviews";
import { ProviderReviews } from "@/features/reviews/server";
import { Link, redirect } from "@/i18n/navigation";
import { bookServicePath } from "../lib/paths";
import { getBookableService } from "../queries/get-bookable-service";
import { BookingForm } from "./booking-form";
import { ListedPrice } from "./listed-price";

/**
 * The booking page for one professional's service: who and what is being booked, then the booking form. Without a
 * saved address (or when adding one) the address form comes first. Reads the session: render inside <Suspense>.
 */
export async function BookService({
  providerServiceId,
  addAddress,
}: {
  providerServiceId: string;
  addAddress: boolean;
}) {
  const path = bookServicePath(providerServiceId);
  const [user, locale, t, tLabel] = await Promise.all([
    requireSession(),
    getLocale(),
    getTranslations("bookings"),
    getTranslations("addresses.form.labels"),
  ]);
  if (!user) {
    redirect({ href: { pathname: LOGIN_PATH, query: { next: path } }, locale });
    return null;
  }
  if (user.needsOnboarding) {
    redirect({ href: { pathname: CUSTOMER_ONBOARDING_PATH, query: { next: path } }, locale });
    return null;
  }

  const [service, addresses, regions] = await Promise.all([
    getBookableService(providerServiceId),
    getAddresses(),
    getRegions("customers"),
  ]);
  if (!service) {
    return (
      <EmptyState
        icon={<CalendarX />}
        title={t("book.unavailableTitle")}
        text={t("book.unavailableText")}
        action={
          <Link href="/services" className={buttonVariants({ variant: "outline" })}>
            {t("book.backToServices")}
          </Link>
        }
      />
    );
  }

  const serviceName = locale === "hi" ? service.serviceNameHi : service.serviceNameEn;
  const names = providerNames(service);
  const cities = citiesOf(regions, locale);
  const showAddressForm = addAddress || !addresses || addresses.length === 0;

  return (
    <div className="flex flex-col gap-6">
      <h1 className="text-2xl font-bold tracking-tight sm:text-3xl">
        {t("book.title", { service: serviceName })}
      </h1>
      <Card className="flex flex-col gap-4 p-5">
        <div className="flex items-start gap-3">
          <ProviderAvatar providerId={service.id} photoId={service.photoId} name={names.title} />
          <div className="flex min-w-0 flex-col gap-1">
            <p className="font-semibold">{names.title}</p>
            {names.owner && (
              <p className="text-sm text-muted-foreground">{t("detail.owner", { name: names.owner })}</p>
            )}
            {names.businessName && <p className="text-sm text-muted-foreground">{names.businessName}</p>}
            {service.pmVishwakarma && (
              <Badge variant="accent" className="self-start">
                <Award className="size-3" aria-hidden="true" />
                {t("book.pmVishwakarma")}
              </Badge>
            )}
            <RatingSummary avg={service.ratingAvg} count={service.ratingCount} />
            <Link
              href={providerProfilePath(service.id)}
              className="tap-area self-start text-sm font-medium text-primary underline-offset-4 hover:underline focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
            >
              {t("book.seeProfile")}
            </Link>
          </div>
        </div>
        <ListedPrice
          pricingType={service.pricingType}
          priceMinPaise={service.priceMinPaise}
          priceMaxPaise={service.priceMaxPaise}
          unit={service.unit}
          visitFeePaise={service.visitFeePaise}
          visitFeeWaivedAbovePaise={service.visitFeeWaivedAbovePaise}
          explain
        />
      </Card>

      <Card className="flex flex-col gap-5 p-5 sm:p-6">
        {showAddressForm ? (
          <>
            <div>
              <h2 className="text-lg font-semibold">{t("book.addAddressTitle")}</h2>
              <p className="text-sm text-muted-foreground">{t("book.addAddressText")}</p>
            </div>
            <AddressForm cities={cities} defaultRegionId={user.homeRegionId} nextHref={path} />
          </>
        ) : (
          <BookingForm
            providerId={service.id}
            providerServiceId={providerServiceId}
            addAddressHref={`${path}?address=new`}
            addresses={addresses.map((a) => {
              const known = knownAddressLabel(a.label);
              return {
                id: a.id,
                isDefault: a.isDefault,
                title: known ? tLabel(known) : (a.label ?? a.line1),
                detail: addressText(a, locale),
              };
            })}
          />
        )}
      </Card>

      <ProviderReviews
        providerId={service.id}
        ratingAvg={service.ratingAvg}
        ratingCount={service.ratingCount}
      />
    </div>
  );
}
