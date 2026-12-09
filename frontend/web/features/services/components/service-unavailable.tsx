import { Hourglass } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { buttonVariants } from "@/components/ui/button";
import { Card } from "@/components/ui/card";
import { localizedName, type CategoryItem, type RegionItem } from "@/features/catalog";
import { Link } from "@/i18n/navigation";

/** Shown when a customer opens a service that is not offered in their city yet. */
export async function ServiceUnavailable({ service, city }: { service: CategoryItem; city: RegionItem }) {
  const [t, locale] = await Promise.all([getTranslations("services.unavailable"), getLocale()]);
  const values = { service: localizedName(service, locale), city: localizedName(city, locale) };
  return (
    <Card className="flex flex-col items-start gap-4 p-6 sm:p-8">
      <span className="grid size-12 place-items-center rounded-full bg-accent-soft text-navy-900">
        <Hourglass className="size-6" aria-hidden="true" />
      </span>
      <div className="flex flex-col gap-2">
        <h2 className="text-xl font-bold">{t("heading", values)}</h2>
        <p className="text-muted-foreground">{t("body", values)}</p>
        <p className="text-muted-foreground">{t("meanwhile")}</p>
      </div>
      <Link
        href={{ pathname: "/services", query: { city: city.id } }}
        className={buttonVariants({ size: "lg" })}
      >
        {t("browse", values)}
      </Link>
    </Card>
  );
}
