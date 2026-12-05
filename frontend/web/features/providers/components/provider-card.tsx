import { BadgeCheck, Briefcase, MapPin, Star } from "lucide-react";
import { useLocale, useTranslations } from "next-intl";
import { DemoBadge } from "@/components/shared/demo-badge";
import { Badge } from "@/components/ui/badge";
import { Card } from "@/components/ui/card";
import { formatPaise } from "@/lib/format-money";
import type { ProviderSummary } from "../types/provider-summary";

/** Provider summary card. Demo data shows a "Demo profile" badge and never a "Verified" badge. */
export function ProviderCard({ provider }: { provider: ProviderSummary }) {
  const t = useTranslations("providers.card");
  const tTrades = useTranslations("services.trades");
  const locale = useLocale();
  const initials = provider.displayName
    .split(" ")
    .slice(0, 2)
    .map((word) => word[0])
    .join("");

  return (
    <Card className="flex h-full flex-col gap-4 p-5">
      <div className="flex items-start gap-3">
        <span
          aria-hidden="true"
          className="grid size-12 shrink-0 place-items-center rounded-full bg-primary text-sm font-bold text-primary-foreground"
        >
          {initials}
        </span>
        <div className="flex min-w-0 flex-col gap-1">
          <h3 className="truncate font-semibold text-foreground">{provider.displayName}</h3>
          <p className="text-sm text-muted-foreground">{tTrades(provider.trade)}</p>
        </div>
      </div>

      <div className="flex flex-wrap gap-1.5">
        {provider.isDemo ? (
          <DemoBadge />
        ) : (
          provider.isVerified && (
            <Badge variant="success">
              <BadgeCheck className="size-3" aria-hidden="true" />
              {t("verified")}
            </Badge>
          )
        )}
      </div>

      <ul className="flex flex-col gap-2 text-sm text-muted-foreground">
        <li className="flex items-center gap-2">
          <Star className="size-4 fill-accent text-accent" aria-hidden="true" />
          <span>
            <span className="font-semibold text-foreground">{provider.rating.toFixed(1)}</span>{" "}
            {t("reviews", { count: provider.ratingCount })}
          </span>
        </li>
        <li className="flex items-center gap-2">
          <Briefcase className="size-4" aria-hidden="true" />
          {t("experience", { years: provider.experienceYears })}
        </li>
        <li className="flex items-center gap-2">
          <MapPin className="size-4" aria-hidden="true" />
          {provider.city}
        </li>
      </ul>

      <p className="mt-auto border-t border-border pt-3 text-sm">
        {provider.startingPricePaise === null ? (
          <span className="text-muted-foreground">{t("priceOnInspection")}</span>
        ) : (
          <>
            <span className="text-muted-foreground">{t("startingFrom")} </span>
            <span className="font-semibold text-foreground">
              {formatPaise(provider.startingPricePaise, locale)}
            </span>
          </>
        )}
      </p>
    </Card>
  );
}
