import "server-only";
import { getLocale } from "next-intl/server";
import { getCurrentUser } from "@/features/auth/server";
import { citiesOf, localizedName, type RegionItem } from "@/features/catalog";
import { getRegions } from "@/features/catalog/server";

/**
 * The customer's city for browsing services: ?city= (a live city id), else a typed location that matches a live
 * city's name, else the signed-in customer's own city. Null when none is known. Reads cookies: render in <Suspense>.
 */
export async function getSelectedCity({
  city,
  location,
}: {
  city?: string;
  location?: string;
}): Promise<{ city: RegionItem | null; cities: RegionItem[] }> {
  const [regions, locale] = await Promise.all([getRegions("customers"), getLocale()]);
  const cities = citiesOf(regions, locale);

  const byId = city ? cities.find((c) => c.id === city) : undefined;
  if (byId) return { city: byId, cities };

  const typed = location?.trim().toLowerCase();
  const byName = typed
    ? cities.find((c) =>
        [c.nameEn, c.nameHi, localizedName(c, locale)].some((n) => n.toLowerCase() === typed),
      )
    : undefined;
  if (byName) return { city: byName, cities };

  const user = await getCurrentUser();
  return { city: cities.find((c) => c.id === user?.homeRegionId) ?? null, cities };
}
