import { Award, Briefcase, MapPin, Star } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { Badge } from "@/components/ui/badge";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { bookServicePath } from "@/features/bookings";
import { providerProfilePath } from "@/features/portfolio";
import { Link } from "@/i18n/navigation";
import { formatPaise } from "@/lib/format-money";
import type { ProviderSearchItem } from "../types/provider-search";
import { ProviderAvatar } from "./provider-avatar";
import { VerifiedBadge } from "./verified-badge";

/**
 * A real, approved professional in search results: photo, name, PM Vishwakarma badge (checked by our team), rating,
 * experience, distance, and their price for the service, including the visit charge and when it is waived.
 */
export function ProviderResultCard({ provider }: { provider: ProviderSearchItem }) {
  const t = useTranslations("providers.result");
  const locale = useLocale();
  const money = (paise: number | string | null | undefined) => formatPaise(Number(paise ?? 0), locale);
  const ratingCount = Number(provider.ratingCount);
  const experience = provider.experienceYears == null ? null : Number(provider.experienceYears);
  const price =
    provider.priceMinPaise == null
      ? null
      : provider.priceMaxPaise == null
        ? money(provider.priceMinPaise)
        : `${money(provider.priceMinPaise)} – ${money(provider.priceMaxPaise)}`;
  // A business is listed under its business name, with the verified owner's name below.
  const isBusiness = provider.accountType === "business" && provider.businessName != null;
  const title = isBusiness ? provider.businessName! : provider.displayName;
  const subtitle = isBusiness ? t("owner", { name: provider.displayName }) : provider.businessName;

  return (
    <Card
      className={
        provider.pmVishwakarma
          ? "flex h-full flex-col gap-4 border-accent/60 p-5"
          : "flex h-full flex-col gap-4 p-5"
      }
    >
      <div className="flex items-start gap-3">
        <ProviderAvatar providerId={provider.id} photoId={provider.photoId} name={title} />
        <div className="flex min-w-0 flex-col gap-0.5">
          <h3 className="truncate font-semibold">
            <Link
              href={providerProfilePath(provider.id)}
              className="underline-offset-4 hover:underline focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
            >
              {title}
            </Link>
          </h3>
          {subtitle && <p className="truncate text-sm text-muted-foreground">{subtitle}</p>}
          <p className="text-sm text-muted-foreground">
            {locale === "hi" ? provider.serviceNameHi : provider.serviceNameEn}
          </p>
        </div>
      </div>

      <div className="flex flex-wrap gap-1.5">
        {provider.pmVishwakarma && (
          <Badge variant="accent">
            <Award className="size-3" aria-hidden="true" />
            {t("pmVishwakarma")}
          </Badge>
        )}
        <VerifiedBadge accountType={provider.accountType} teamSizeBand={provider.teamSizeBand} />
      </div>

      <ul className="flex flex-col gap-2 text-sm text-muted-foreground">
        <li className="flex items-center gap-2">
          <Star className="size-4 fill-accent text-accent" aria-hidden="true" />
          {ratingCount > 0 ? (
            <span>
              <span className="font-semibold text-foreground">{Number(provider.ratingAvg).toFixed(1)}</span>{" "}
              {t("reviews", { count: ratingCount })}
            </span>
          ) : (
            <span>{t("newProfessional")}</span>
          )}
        </li>
        {(experience != null || Number(provider.completedJobsCount) > 0) && (
          <li className="flex items-center gap-2">
            <Briefcase className="size-4" aria-hidden="true" />
            {[
              experience != null ? t("experience", { years: experience }) : null,
              Number(provider.completedJobsCount) > 0
                ? t("jobs", { count: Number(provider.completedJobsCount) })
                : null,
            ]
              .filter(Boolean)
              .join(" · ")}
          </li>
        )}
        <li className="flex items-center gap-2">
          <MapPin className="size-4" aria-hidden="true" />
          {Number(provider.distanceKm) < 1
            ? t("nearby")
            : t("distance", { km: Number(provider.distanceKm).toFixed(1) })}
        </li>
      </ul>

      <div className="mt-auto flex flex-col gap-1 border-t border-border pt-3 text-sm">
        {price === null ? (
          <span className="text-muted-foreground">{t("onInspection")}</span>
        ) : (
          <span>
            <span className="font-semibold text-foreground">
              {t(`price.${pricingKey(provider.pricingType)}`, { price, unit: provider.unit ?? "" })}
            </span>
          </span>
        )}
        {provider.pricingType === "per_visit" && provider.visitFeeWaivedAbovePaise != null && (
          <span className="text-success">
            {t("visitWaived", { amount: money(provider.visitFeeWaivedAbovePaise) })}
          </span>
        )}
        <Link
          href={providerProfilePath(provider.id)}
          className={buttonVariants({ variant: "outline", width: "full", className: "mt-2" })}
        >
          {t("seeWork")}
        </Link>
        <Link
          href={bookServicePath(provider.providerServiceId)}
          className={buttonVariants({ width: "full" })}
          aria-label={t("bookLabel", { name: provider.displayName })}
        >
          {t("book")}
        </Link>
      </div>
    </Card>
  );
}

const PRICING_KEYS = ["per_visit", "per_hour", "per_day", "fixed", "per_unit", "starting_from"] as const;

function pricingKey(type: string): (typeof PRICING_KEYS)[number] {
  return (PRICING_KEYS as readonly string[]).includes(type)
    ? (type as (typeof PRICING_KEYS)[number])
    : "fixed";
}
