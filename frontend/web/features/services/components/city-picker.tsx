import { getLocale } from "next-intl/server";
import { localizedName, type RegionItem } from "@/features/catalog";
import { CitySelect } from "./city-select";

/** Choose the city to browse services in. Choosing applies at once and is remembered. */
export async function CityPicker({
  cities,
  selected,
}: {
  cities: RegionItem[];
  selected: RegionItem | null;
}) {
  const locale = await getLocale();
  return (
    <CitySelect
      cities={cities.map((city) => ({ id: city.id, name: localizedName(city, locale) }))}
      selectedId={selected?.id ?? null}
    />
  );
}
