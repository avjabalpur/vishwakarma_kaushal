import { Award, Briefcase, Languages, MapPin, Star } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { notFound } from "next/navigation";
import { Suspense } from "react";
import { Badge } from "@/components/ui/badge";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { bookServicePath, VisitCharge } from "@/features/bookings";
import { ProviderAvatar, VerifiedBadge } from "@/features/providers";
import { ProviderReviews } from "@/features/reviews/server";
import { Link } from "@/i18n/navigation";
import { formatPaise } from "@/lib/format-money";
import type { ListParams } from "@/lib/list-query";
import { getPublicProfile } from "../queries/get-portfolio";
import type { PublicProviderService } from "../types/portfolio";
import { PortfolioGallery } from "./portfolio-gallery";

/**
 * An approved professional's public page: who they are, their services with prices (each bookable), their past work
 * and what customers said. No phone number or address: those are shared once a booking is confirmed.
 */
export async function ProviderProfile({
  providerId,
  reviewSort,
}: {
  providerId: string;
  reviewSort: ListParams;
}) {
  const [profile, t, locale] = await Promise.all([
    getPublicProfile(providerId),
    getTranslations("portfolio.profile"),
    getLocale(),
  ]);
  if (!profile) notFound();

  const ratingCount = Number(profile.ratingCount);
  const experience = profile.experienceYears == null ? null : Number(profile.experienceYears);
  const jobs = Number(profile.completedJobsCount);
  const city = locale === "hi" ? profile.cityNameHi : profile.cityNameEn;
  const isBusiness = profile.accountType === "business" && profile.businessName != null;

  return (
    <div className="flex flex-col gap-6">
      <Card className="flex flex-col gap-4 p-5 sm:p-6">
        <div className="flex items-start gap-4">
          <ProviderAvatar
            providerId={profile.id}
            photoId={profile.photoId}
            name={profile.displayName}
            size="xl"
          />
          <div className="flex min-w-0 flex-col gap-1">
            <h1 className="text-2xl font-bold">{isBusiness ? profile.businessName : profile.displayName}</h1>
            {isBusiness ? (
              <p className="text-muted-foreground">{t("owner", { name: profile.displayName })}</p>
            ) : (
              profile.businessName && <p className="text-muted-foreground">{profile.businessName}</p>
            )}
            <div className="flex flex-wrap gap-1.5 pt-1">
              <VerifiedBadge accountType={profile.accountType} teamSizeBand={profile.teamSizeBand} />
              {profile.pmVishwakarma && (
                <Badge variant="accent">
                  <Award className="size-3" aria-hidden="true" />
                  {t("pmVishwakarma")}
                </Badge>
              )}
              {!profile.takingBookings && <Badge>{t("paused")}</Badge>}
            </div>
          </div>
        </div>
        {isBusiness && <p className="text-sm text-muted-foreground">{t("businessNote")}</p>}
        <ul className="flex flex-col gap-2 text-sm text-muted-foreground sm:flex-row sm:flex-wrap sm:gap-x-6">
          <li className="flex items-center gap-2">
            <Star className="size-4 fill-accent text-accent" aria-hidden="true" />
            {ratingCount > 0 ? (
              <span>
                <span className="font-semibold text-foreground">{Number(profile.ratingAvg).toFixed(1)}</span>{" "}
                {t("reviews", { count: ratingCount })}
              </span>
            ) : (
              t("newProfessional")
            )}
          </li>
          {(experience != null || jobs > 0) && (
            <li className="flex items-center gap-2">
              <Briefcase className="size-4" aria-hidden="true" />
              {[
                experience != null ? t("experience", { years: experience }) : null,
                jobs > 0 ? t("jobs", { count: jobs }) : null,
              ]
                .filter(Boolean)
                .join(" · ")}
            </li>
          )}
          {city && (
            <li className="flex items-center gap-2">
              <MapPin className="size-4" aria-hidden="true" />
              {city}
            </li>
          )}
          {profile.languages.length > 0 && (
            <li className="flex items-center gap-2">
              <Languages className="size-4" aria-hidden="true" />
              {profile.languages.map((l) => t(`language.${l === "hi" ? "hi" : "en"}`)).join(", ")}
            </li>
          )}
        </ul>
        {profile.bio && <p className="text-sm whitespace-pre-line">{profile.bio}</p>}
      </Card>

      <section className="flex flex-col gap-3" aria-labelledby="services-title">
        <h2 id="services-title" className="text-lg font-semibold">
          {t("services")}
        </h2>
        <VisitCharge
          visitFeePaise={profile.visitFeePaise}
          visitFeeWaivedAbovePaise={profile.visitFeeWaivedAbovePaise}
        />
        {profile.services.length === 0 ? (
          <p className="text-sm text-muted-foreground">{t("noServices")}</p>
        ) : (
          <ul className="grid gap-3 sm:grid-cols-2">
            {profile.services.map((service) => (
              <li key={service.providerServiceId}>
                <ServiceRow
                  service={service}
                  locale={locale}
                  canBook={profile.takingBookings}
                  name={profile.displayName}
                />
              </li>
            ))}
          </ul>
        )}
      </section>

      <PortfolioGallery providerId={profile.id} projects={profile.projects} />

      <Suspense
        fallback={
          <div className="h-40 animate-pulse rounded-(--radius-card) bg-border/60" aria-hidden="true" />
        }
      >
        <ProviderReviews
          providerId={profile.id}
          ratingAvg={profile.ratingAvg}
          ratingCount={profile.ratingCount}
          pathname={`/professionals/${profile.id}`}
          list={reviewSort}
        />
      </Suspense>
    </div>
  );
}

async function ServiceRow({
  service,
  locale,
  canBook,
  name,
}: {
  service: PublicProviderService;
  locale: string;
  canBook: boolean;
  name: string;
}) {
  const t = await getTranslations("portfolio.profile");
  const money = (paise: number | string) => formatPaise(Number(paise), locale);
  const serviceName = locale === "hi" ? service.nameHi : service.nameEn;
  const price =
    service.priceMinPaise == null
      ? null
      : service.priceMaxPaise == null
        ? money(service.priceMinPaise)
        : `${money(service.priceMinPaise)} – ${money(service.priceMaxPaise)}`;

  return (
    <Card className="flex h-full flex-col gap-2 p-4">
      <h3 className="font-medium">{serviceName}</h3>
      <p className="text-sm">
        {price === null ? (
          <span className="text-muted-foreground">{t("onInspection")}</span>
        ) : (
          <span className="font-semibold">
            {t(`price.${pricingKey(service.pricingType)}`, { price, unit: service.unit ?? "" })}
          </span>
        )}
      </p>
      {canBook && (
        <Link
          href={bookServicePath(service.providerServiceId)}
          className={buttonVariants({ size: "sm", className: "mt-auto self-start" })}
          aria-label={t("bookLabel", { service: serviceName, name })}
        >
          {t("book")}
        </Link>
      )}
    </Card>
  );
}

const PRICING_KEYS = ["per_hour", "per_day", "fixed", "per_unit", "starting_from"] as const;

function pricingKey(type: string): (typeof PRICING_KEYS)[number] {
  return (PRICING_KEYS as readonly string[]).includes(type)
    ? (type as (typeof PRICING_KEYS)[number])
    : "fixed";
}
