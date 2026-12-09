import { MapPin } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { Button } from "@/components/ui/button";
import { localizedName, type RegionItem } from "@/features/catalog";

/**
 * Choose the city to browse. A plain GET form (works without JavaScript): it reloads the current page with ?city=,
 * keeping the search text.
 */
export async function CityPicker({
  cities,
  selected,
  query,
}: {
  cities: RegionItem[];
  selected: RegionItem | null;
  query?: string;
}) {
  const [t, locale] = await Promise.all([getTranslations("services.city"), getLocale()]);
  return (
    <form method="get" className="flex flex-col gap-2 sm:flex-row sm:items-end">
      {query && <input type="hidden" name="q" value={query} />}
      <label className="flex flex-1 flex-col gap-1.5 sm:max-w-xs">
        <span className="flex items-center gap-1.5 text-sm font-medium">
          <MapPin className="size-4 text-primary" aria-hidden="true" />
          {t("label")}
        </span>
        <select
          name="city"
          defaultValue={selected?.id ?? ""}
          required
          className="h-11 rounded-(--radius-control) border border-border bg-surface px-3 text-base focus-visible:ring-2 focus-visible:ring-ring focus-visible:outline-none"
        >
          <option value="" disabled>
            {t("placeholder")}
          </option>
          {cities.map((city) => (
            <option key={city.id} value={city.id}>
              {localizedName(city, locale)}
            </option>
          ))}
        </select>
      </label>
      <Button type="submit" variant="outline">
        {selected ? t("change") : t("show")}
      </Button>
    </form>
  );
}
