import { MapPin } from "lucide-react";
import { getLocale, getTranslations } from "next-intl/server";
import { EmptyState } from "@/components/shared/empty-state";
import { LOGIN_PATH } from "@/features/auth";
import { getCurrentUser } from "@/features/auth/server";
import { citiesOf } from "@/features/catalog";
import { getRegions } from "@/features/catalog/server";
import { redirect } from "@/i18n/navigation";
import { getAddresses } from "../queries/get-addresses";
import { AddAddress } from "./add-address";
import { AddressItem } from "./address-item";

/** Most addresses a person can save (the API checks it). */
const MAX_ADDRESSES = 10;

/** The signed-in user's saved addresses: add, change, choose the default, delete. Render inside <Suspense>. */
export async function AddressBook() {
  const [user, addresses, regions, t, tCommon, locale] = await Promise.all([
    getCurrentUser(),
    getAddresses(),
    getRegions("customers"),
    getTranslations("addresses.list"),
    getTranslations("common"),
    getLocale(),
  ]);
  if (!user) {
    redirect({ href: { pathname: LOGIN_PATH, query: { next: "/account/addresses" } }, locale });
    return null;
  }
  if (!addresses) return <EmptyState title={tCommon("tryAgain")} />;

  const cities = citiesOf(regions, locale);
  return (
    <div className="flex flex-col gap-4">
      {addresses.length === 0 ? (
        <EmptyState icon={<MapPin />} title={t("emptyTitle")} text={t("emptyText")} />
      ) : (
        <ul className="flex flex-col gap-4">
          {addresses.map((address) => (
            <li key={address.id}>
              <AddressItem address={address} cities={cities} />
            </li>
          ))}
        </ul>
      )}
      {addresses.length < MAX_ADDRESSES ? (
        <AddAddress cities={cities} defaultRegionId={user.homeRegionId} />
      ) : (
        <p className="text-sm text-muted-foreground">{t("full", { max: MAX_ADDRESSES })}</p>
      )}
    </div>
  );
}
