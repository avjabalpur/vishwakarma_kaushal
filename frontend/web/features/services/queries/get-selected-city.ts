import "server-only";
import { cookies } from "next/headers";
import { getLocale } from "next-intl/server";
import { getCurrentUser } from "@/features/auth/server";
import { citiesOf, localizedName, type RegionItem } from "@/features/catalog";
import { getRegions } from "@/features/catalog/server";
import { CITY_COOKIE } from "../types/city";

/**
 * The city for browsing services, in this order: ?city= (a live city id), a typed location that matches a live city's
 * name, the city last chosen on these pages (cookie), then the signed-in user's own city (for a professional, the city
 * they work in). Null when none is known. Reads cookies: render in <Suspense>.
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

  const remembered = (await cookies()).get(CITY_COOKIE)?.value;
  const byCookie = remembered ? cities.find((c) => c.id === remembered) : undefined;
  if (byCookie) return { city: byCookie, cities };

  const user = await getCurrentUser();
  return { city: cities.find((c) => c.id === user?.homeRegionId) ?? null, cities };
}
